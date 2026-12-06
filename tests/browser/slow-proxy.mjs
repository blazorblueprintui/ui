import net from 'node:net';

/**
 * A TCP proxy that holds every chunk, in both directions, for `latencyMs` before passing it on.
 * Order is kept, and chunks in flight do not wait for each other, so it behaves like a distant
 * server rather than a busy one. Use it to type faster than a Blazor Server circuit answers.
 *
 * @param {number} targetPort - The port of the real server on localhost.
 * @param {number} latencyMs - One-way delay; a round trip costs twice this.
 * @returns {Promise<{ url: string, close: () => Promise<void> }>}
 */
export async function startSlowProxy(targetPort, latencyMs) {
    const sockets = new Set();

    const relay = (from, to) => {
        from.on('data', chunk => setTimeout(() => { if (!to.destroyed) to.write(chunk); }, latencyMs));
        from.on('end', () => setTimeout(() => to.end(), latencyMs));
        from.on('error', () => to.destroy());
    };

    const server = net.createServer(client => {
        const upstream = net.connect(targetPort, 'localhost');
        sockets.add(client).add(upstream);
        client.on('close', () => sockets.delete(client));
        upstream.on('close', () => sockets.delete(upstream));
        relay(client, upstream);
        relay(upstream, client);
    });

    await new Promise(resolve => server.listen(0, 'localhost', resolve));

    return {
        url: `http://localhost:${server.address().port}`,
        close: () => new Promise(resolve => {
            sockets.forEach(socket => socket.destroy());
            server.close(() => resolve());
        })
    };
}
