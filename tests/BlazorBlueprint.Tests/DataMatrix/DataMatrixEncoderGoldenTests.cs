using System.Security.Cryptography;
using System.Text;
using BlazorBlueprint.Primitives.DataMatrix;
using Xunit;

namespace BlazorBlueprint.Tests.DataMatrix;

/// <summary>
/// Pins <see cref="DataMatrixEncoder"/> output: the worked example from ISO/IEC 16022, and a set of
/// symbols covering every size and every encodation mode.
/// </summary>
/// <remarks>
/// Every symbol pinned here was decoded with zxing-cpp, an independent reader, and read back as the
/// original value before its hash was recorded. A change that alters one of these grids needs the
/// same check again, not just a new hash.
/// </remarks>
public class DataMatrixEncoderGoldenTests
{
    [Fact]
    public void TheIsoWorkedExampleHasTheStandardsCodewords()
    {
        // ISO/IEC 16022 Annex O: "123456" in a 10 x 10 symbol.
        var symbol = DataMatrixEncoder.Encode("123456");

        Assert.Equal(DataMatrixSymbolSize.Square10, symbol.SymbolSize);
        Assert.Equal(new byte[] { 142, 164, 186, 114, 25, 5, 88, 102 }, symbol.Codewords);
        Assert.Equal(
            "1010101010" + "1100101101" + "1100000100" + "1100011101" + "1100001000" +
            "1000001111" + "1110110000" + "1111011001" + "1001110100" + "1111111111",
            Flatten(symbol));
    }

    public static TheoryData<string, int, DataMatrixEncodingMode, DataMatrixSymbolShape, DataMatrixSymbolSize, DataMatrixSymbolSize, string> Symbols() => new()
    {
        { "digits", 6, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Square10, DataMatrixSymbolSize.Square10, "f7e58976e6780e47ec19ced839b572d7eb2de02e65710683c2d8303787695e68" },
        { "upper", 6, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Square12, DataMatrixSymbolSize.Square12, "889afcc6300055d10fe46a4e92711509c3acb34903cfc17922de1b8879adc353" },
        { "lower", 10, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Square14, DataMatrixSymbolSize.Square14, "74d21f9d1cc9aad53a48db55e488fea8fbf251dc64c22c3bc326634090ebf00b" },
        { "x12", 17, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Square16, DataMatrixSymbolSize.Square16, "0e3c13d21dcf8e3fe1a9be89681458a93c555d69e77bc76937f7cc6d4aed3cfc" },
        { "edifact", 22, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Square18, DataMatrixSymbolSize.Square18, "8cefd530bc693e8efb4757239c4144686d12ef536c8245c9b34e6b02b9fdc2b0" },
        { "latin1", 20, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Square20, DataMatrixSymbolSize.Square20, "b87be28a83c06a012e9f8d8eaf8d296eb9addc588f54bddf230c1c28d53231fd" },
        { "mixed", 34, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Square22, DataMatrixSymbolSize.Square22, "e3a2b4e06b2edf7d1115db5bf28e0d55d4d5bfea1ed5a53f42b57b0bd2c030ca" },
        { "digits", 72, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Square24, DataMatrixSymbolSize.Square24, "011e11e7c7cac08b89f38779dd0fd40c4b087129dd7114e7407178377009d2ae" },
        { "upper", 64, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Square26, DataMatrixSymbolSize.Square26, "a3bf803d451cff2c5b44e7325748abb21cc92f4aae22df76d2433b3eaabc4a9d" },
        { "lower", 91, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Square32, DataMatrixSymbolSize.Square32, "2cff98e5e5091c510e65f6dc57c21e365212aaa984d7801ab9bca2b3f632d660" },
        { "x12", 127, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Square36, DataMatrixSymbolSize.Square36, "9113fe31cc3b8f1cce3283b0d33125491a0d25fbdbb0d22c7ce0b1969722ec4b" },
        { "edifact", 150, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Square40, DataMatrixSymbolSize.Square40, "8ccc53f6954ef70db6c12aa728b8730cbbea91f17421d4e8a898e96447242e71" },
        { "latin1", 142, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Square44, DataMatrixSymbolSize.Square44, "aa32f5e58afc6fa958969b5c92179202e4c6224766c5350aa45cf653b2b71be6" },
        { "mixed", 187, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Square48, DataMatrixSymbolSize.Square48, "fa1d0aa9b996cc395f8bef962103c3921e71ed95bfbcda48b83666030e3d0584" },
        { "digits", 408, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Square52, DataMatrixSymbolSize.Square52, "3bc9b9a7eac8982902a6082ef57cfa327b11a05f39e4323c2ac767c56b957af5" },
        { "upper", 418, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Square64, DataMatrixSymbolSize.Square64, "acc179bcb61666a81d37c0595cb8aaa7a5a50a0680e927c32b22a7436e17cd78" },
        { "lower", 550, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Square72, DataMatrixSymbolSize.Square72, "2895d6aff256b3f9a1d62eb173ee99d35958e0fa7b6bb494d5afc1dbb04283c9" },
        { "x12", 683, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Square80, DataMatrixSymbolSize.Square80, "e1903d6f835f7c67cfef341c85fa96dab2f67765eba623d5d619492c1c2b1db1" },
        { "edifact", 766, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Square88, DataMatrixSymbolSize.Square88, "7c090d36413c25bb1f1cc52e1fae07106305df603e79f949da42e8c58d034242" },
        { "latin1", 693, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Square96, DataMatrixSymbolSize.Square96, "bacb299f0e5aa8f3c1ab6afc47fdbe995b514f0e39ff2fa76771cc73cb7c0f38" },
        { "mixed", 885, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Square104, DataMatrixSymbolSize.Square104, "85bd8ac93601c41be9cb09fcfb3aaa11beb95a84005f41f376aafccbce42e058" },
        { "digits", 2100, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Square120, DataMatrixSymbolSize.Square120, "30a88e8f7af41008c2db5213cf1d5c04bd48a884a3ae99a99739a0ba1d4a3411" },
        { "upper", 1955, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Square132, DataMatrixSymbolSize.Square132, "17be4169f70fc50c59bedd191718bcbe16e07fca3dc59c8a66cd4e0e4fe9f595" },
        { "lower", 2335, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Square144, DataMatrixSymbolSize.Square144, "44837ccd9a850344cdf35cdab99992cbe1cfe8b102da3ea6ddf0adadb02b377c" },
        { "x12", 6, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Rectangle8x18, DataMatrixSymbolSize.Rectangle8x18, "3199a65c93148840bbe3a75e30acfe2b884a87e306b0ffff448507d377bb99ce" },
        { "edifact", 12, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Rectangle8x32, DataMatrixSymbolSize.Rectangle8x32, "58bdc49a40293b51dea9950db1685709975bdaf0ee514193d2aeaeebc760711e" },
        { "latin1", 15, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Rectangle12x26, DataMatrixSymbolSize.Rectangle12x26, "cef49b63d4df7c8b229e5ccacd27880f1b7e4182a25fb57a248de5c23e093445" },
        { "mixed", 25, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Rectangle12x36, DataMatrixSymbolSize.Rectangle12x36, "bbeb1693727c5b193c67d6d493d391352cc0697074cd0db35b896981855be3ba" },
        { "digits", 64, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Rectangle16x36, DataMatrixSymbolSize.Rectangle16x36, "582b1b9e907418072e6a2f599ed310629c17cee02f7e9c4504583af8116dc912" },
        { "upper", 72, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Rectangle16x48, DataMatrixSymbolSize.Rectangle16x48, "70ded341aecae8e7bf1d756792fc67b85ded7716950a26018a1aa6e54c8fa6d5" },
        { "lower", 25, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Dmre8x48, DataMatrixSymbolSize.Dmre8x48, "dab7fc9f63cd59cbae93502d360cc66f1def349edfdd6d197cb0dd06ba4e8f37" },
        { "x12", 34, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Dmre8x64, DataMatrixSymbolSize.Dmre8x64, "71903053dc05eb3a46f3bdaad75e9ef34c8bb051a11795e012fe27bec9bc7c14" },
        { "edifact", 41, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Dmre8x80, DataMatrixSymbolSize.Dmre8x80, "61468afb3efd5c41a789f66bdb304e7695497b55c8599725d0c5e3f47977a6f0" },
        { "latin1", 36, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Dmre8x96, DataMatrixSymbolSize.Dmre8x96, "93aeb7fdf16bcaa68c802b3125531e1c92803b1eb0c6e80a14a16df07a99da8e" },
        { "mixed", 49, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Dmre8x120, DataMatrixSymbolSize.Dmre8x120, "728eae8f7d6f2b447e0b20ee06e47d6075d99bd8d8170d62d205c2db80b811eb" },
        { "digits", 126, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Dmre8x144, DataMatrixSymbolSize.Dmre8x144, "9f68902379799da7cb189586223341dc22e01f26c0a682b1f42b07a02ac8f0e6" },
        { "upper", 63, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Dmre12x64, DataMatrixSymbolSize.Dmre12x64, "e5a12a0f5f3a1e53ffd4f2c14d64ed2b0fab3b965c30b892ae5f9147920f036a" },
        { "lower", 94, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Dmre12x88, DataMatrixSymbolSize.Dmre12x88, "6d42b0e30542ac632201a124db33345344c2c6bc8aff5c9cb41375e51918138b" },
        { "x12", 91, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Dmre16x64, DataMatrixSymbolSize.Dmre16x64, "8d6fccdf4ea32f78452c0ea3ca944ccc7e045674e5ab8b8b9f957fc0f1f7e35e" },
        { "edifact", 57, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Dmre20x36, DataMatrixSymbolSize.Dmre20x36, "902f6c2924b11c59b27b042c172f7514fda69fc2780087f885da70b947192d50" },
        { "latin1", 54, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Dmre20x44, DataMatrixSymbolSize.Dmre20x44, "179e2b2a193cda4217ed56131fc9b8cf1172b3925ee69dc8c67c9e26c5b21fd3" },
        { "mixed", 92, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Dmre20x64, DataMatrixSymbolSize.Dmre20x64, "bcd150cec37b6d5124512db00e7350dbeef6dc74bd2d381f772a3270a9cc2add" },
        { "digits", 144, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Dmre22x48, DataMatrixSymbolSize.Dmre22x48, "c9b2c4a182741993e13df3b2f00c4e7eee9645b6481d788745d4b8215b0a1e6e" },
        { "upper", 118, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Dmre24x48, DataMatrixSymbolSize.Dmre24x48, "5aca5cfbde25fa98973895a99d9693d434114bce0e260b376519c759b7498c85" },
        { "lower", 160, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Dmre24x64, DataMatrixSymbolSize.Dmre24x64, "4e90aee204b934856c8b72b09f6fd612852196161f0dbf277a24b3a5515b5a16" },
        { "x12", 103, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Dmre26x40, DataMatrixSymbolSize.Dmre26x40, "3ea3916b5feaf39cea74fb70e18e5d33c51c7fa47d93d2d6ddafabda91656fd3" },
        { "edifact", 118, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Dmre26x48, DataMatrixSymbolSize.Dmre26x48, "c7a3edfab1ea07d9aacd8bc0ff828c284de113a85dab9f7fca5b70029354fe7b" },
        { "latin1", 116, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Dmre26x64, DataMatrixSymbolSize.Dmre26x64, "2fa14dc97cb181637279e5783f0ec45436b98bc1f731f5864d563e6368156c69" },
        { "mixed", 1, DataMatrixEncodingMode.Ascii, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square10, "b11c5d4236076f61bde81bff5690de7c64ebd756cd92e345f1c209ebb6a4bc92" },
        { "mixed", 2, DataMatrixEncodingMode.Ascii, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square10, "9ea6e30a2d6b85fdfe3a7ee4292543c2925ca3a2c7501209038a98b405788a3d" },
        { "mixed", 3, DataMatrixEncodingMode.Ascii, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square10, "ab710a07790e8e3fe4072cf4bf14af6abb3a453c94e712293c5e2f731f42f46c" },
        { "mixed", 4, DataMatrixEncodingMode.Ascii, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square12, "072ee7d632281512eb13ed2fbd46232904ce92a8139ae71987fa8eb08ca56dda" },
        { "mixed", 5, DataMatrixEncodingMode.Ascii, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square12, "4335f0aafcf7f209e83859b6a9a405d97fc857fa5c789f5474ae4efc3a02299d" },
        { "mixed", 17, DataMatrixEncodingMode.Ascii, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square18, "20cab8c4e4b2f17d378407314013478f5ef576a280127ca3098f2417631d89b0" },
        { "mixed", 40, DataMatrixEncodingMode.Ascii, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square26, "d9961081dd84627f73989c42bef72387dbf8764e12ffef3002d22b7088ef9113" },
        { "mixed", 1, DataMatrixEncodingMode.C40, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square10, "b11c5d4236076f61bde81bff5690de7c64ebd756cd92e345f1c209ebb6a4bc92" },
        { "mixed", 2, DataMatrixEncodingMode.C40, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square10, "d9ee1345be274ea0ea2b607b9cb6d1b96524f3d8218d4eafa1647c147b6209aa" },
        { "mixed", 3, DataMatrixEncodingMode.C40, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square12, "c861231cfa1aa6cc7dbe3e71b19192b61f8d6ed2a473cb634691752a169bc499" },
        { "mixed", 4, DataMatrixEncodingMode.C40, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square14, "72a5ba9674e556569f0b06f8a4e035d59397dcc1306e014904e0407644b76a4e" },
        { "mixed", 5, DataMatrixEncodingMode.C40, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square14, "f2b32312deb1ca6636bee7db4c9cbadc7d6cf0b790fe71ffbb175e4e79bd279b" },
        { "mixed", 17, DataMatrixEncodingMode.C40, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square18, "ee160c62e6aa3ba2623f9ee932903549457e9e1848af8ef906f305fb1d72d5d6" },
        { "mixed", 40, DataMatrixEncodingMode.C40, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square32, "a9ea3187a438dcf162b322e8f624dc415f4b436343125c4deba861c8f2c39521" },
        { "lower", 1, DataMatrixEncodingMode.Text, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square10, "d111bfb12c8e99f33e41e930267b43af1d2c754285c4e8c48f2b92e641be0d1a" },
        { "lower", 2, DataMatrixEncodingMode.Text, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square10, "95e3cbe31f1b65e4a968e86c3cb57a3bc0434ca6c751bf750cce1fdec650077b" },
        { "lower", 3, DataMatrixEncodingMode.Text, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square10, "a42d0f681860c2b90e46602271cff94cb480a187972113d11cfca935b134132d" },
        { "lower", 4, DataMatrixEncodingMode.Text, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square12, "f84ed36e47d97ee06e10e9bbbb107b5b928d67d5c36c48538acaae4a5b62c1a9" },
        { "lower", 5, DataMatrixEncodingMode.Text, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square12, "81a10dc0fc0fe06e816af843b7aaaac4a7e6ba6d1b25fec80b0668a2353dc8f4" },
        { "lower", 17, DataMatrixEncodingMode.Text, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square18, "3f7d7818962ce4bcbbb6e2c9d818766abcfc7e06e9b37019befef527ce6ac792" },
        { "lower", 40, DataMatrixEncodingMode.Text, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square22, "39824a09bd395b18cb50eee84ab4d9b8d884bcac0b0873b561a9c651b1e49116" },
        { "x12", 1, DataMatrixEncodingMode.X12, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square10, "277b2de2185e2333ea29922766bb43bcbaa30c6fe771469a3e53c895e48669a0" },
        { "x12", 2, DataMatrixEncodingMode.X12, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square10, "6506efb90c5f21492107c4d0d75657e72d05647c3b8dfe4007ecad2074d5d266" },
        { "x12", 3, DataMatrixEncodingMode.X12, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square10, "4ae9d782bb0435edb15007d385436ab5ad6e8fccec358ca428d1fc3f07b513ca" },
        { "x12", 4, DataMatrixEncodingMode.X12, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square12, "26529087d6fb492fb9b39daae2c180e8c766f7de55ffeb86050cf158ffa528d5" },
        { "x12", 5, DataMatrixEncodingMode.X12, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square14, "532cfd76b2b2240414324fbba401389f1dc6cf2123089343b72352c5a2061dc8" },
        { "x12", 17, DataMatrixEncodingMode.X12, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square16, "0e3c13d21dcf8e3fe1a9be89681458a93c555d69e77bc76937f7cc6d4aed3cfc" },
        { "x12", 40, DataMatrixEncodingMode.X12, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square22, "7e641c7ffd301070a4d71af4061026e8d5f9d60a5f63beb0c8437431bf1211e9" },
        { "edifact", 1, DataMatrixEncodingMode.Edifact, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square10, "3af4d7159ce7ae0a0614bb83be14da7145329946a49e4d34d84f9bb4dafe7836" },
        { "edifact", 2, DataMatrixEncodingMode.Edifact, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square10, "702ed5b1cbc026fdb93f67ea0e138f5c0f9737413e3bd1a8b5ef724c38aa8a68" },
        { "edifact", 3, DataMatrixEncodingMode.Edifact, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square12, "ea78a2798d82297965116f1e4c00017e1b8536b8d86721ae7aad9f7d73e60845" },
        { "edifact", 4, DataMatrixEncodingMode.Edifact, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square12, "76059fd1140cb12db33ab205a0c24204d0dd3c80569634a35897cae96dfe93eb" },
        { "edifact", 5, DataMatrixEncodingMode.Edifact, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square12, "b7f6164ca2b8b1911113586e56c154735935a6c702893c6a89b1d2312eabb9d7" },
        { "edifact", 17, DataMatrixEncodingMode.Edifact, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square18, "4b1183ebada85087e5e63535758aa7940299f9dd7864ac08492b3f3aa8df0c55" },
        { "edifact", 40, DataMatrixEncodingMode.Edifact, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square24, "922648b8ea06aa9570f4c6c4ed179348eb95d41c2d4b02d7398c5e5351da5576" },
        { "latin1", 1, DataMatrixEncodingMode.Base256, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square10, "ba9b0f6dbf8f051048fe39f2e341ff4f027d6f6489f804748183532edf7e6846" },
        { "latin1", 2, DataMatrixEncodingMode.Base256, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square12, "931117b13f13259936fa40f6780b80c853e78013a0429bc4b61f79c11bf9b995" },
        { "latin1", 3, DataMatrixEncodingMode.Base256, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square12, "a8954285705670c0ebd62429ee48166863555a59ee170effb09d4ebff5252678" },
        { "latin1", 4, DataMatrixEncodingMode.Base256, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square14, "edac299c221b4a466cbd87f2cbad8ecc08b43e320664396c64e463d65188754f" },
        { "latin1", 5, DataMatrixEncodingMode.Base256, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square14, "50096307de21da3562caa62485b4c7df18df442ff69e1586a6f0018d8b629ac2" },
        { "latin1", 17, DataMatrixEncodingMode.Base256, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square20, "cb6ff47c6ba57415f59396e6c4ceb7e7b1d65bdf44eeda909c32293cb143e0c2" },
        { "latin1", 40, DataMatrixEncodingMode.Base256, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square26, "cc00ebcab34dcdb3cd87097d2d36047a08875fb8325ba430e5feb8a01bf4d6f9" },
        { "digits", 6, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square10, "f7e58976e6780e47ec19ced839b572d7eb2de02e65710683c2d8303787695e68" },
        { "digits", 30, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square18, "51e9c3986ae037e8e9712ea9de59be952adea82d6a7e3cd2bb2d172e77b43593" },
        { "digits", 90, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square32, "5e93593eef7b05545fdd2e8f3ff259d6d4dca39bf9309af34164a00efb0d5578" },
        { "upper", 6, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square12, "889afcc6300055d10fe46a4e92711509c3acb34903cfc17922de1b8879adc353" },
        { "upper", 30, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square20, "73d94ba443ba0765924d881f1dd1b739cc773a329a4ac93a6465dd339d3ecef1" },
        { "upper", 90, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square32, "51030169cdc142e0fd293b266075da493187a3785c699f9d5f07d5857b8f4d11" },
        { "lower", 6, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square12, "de6eaf015047c3ccabacb836316dbf0baa121f97eb70e0d3a6f92b4397f795c7" },
        { "lower", 30, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square20, "16a825c802f2a1caa234de1ca108cb15c28e09da0205f93a71617f11a6099a12" },
        { "lower", 90, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square32, "be10c957b150da7704db7a3e5c13dc9e2815d563810cd0ff744bc30f4077c98b" },
        { "x12", 6, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square12, "f637d1275b9ee5966d01ffcd1799893f9d311ac83b60db3143ff98de76a02642" },
        { "x12", 30, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square20, "3bc24aeba46efcdb9ce7247e6179ef4eab107bdfccc164555ff53a1a99a7e2ce" },
        { "x12", 90, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square32, "cad80580897fdabcfac6b4989fc4a74560ccab91be232af08ee73f1e337529e0" },
        { "edifact", 6, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square14, "7247f0da4196322ad61bdb9ea51f469c45c066f2ab207022007714b834f17982" },
        { "edifact", 30, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square22, "b1f5a177dbd2877e25be166d4e35eb60c722d3a8d88bfaff1f85fae97a443a6f" },
        { "edifact", 90, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square36, "b2d7224e14dfb5a4a1bdcf8eaf629ae8fcb7b9021c63a41fadfdfe81f1b55ad9" },
        { "latin1", 6, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square14, "479f9d534fd63bef8c7cf9aa82ca7ab4459503ba2ed464482941a075032d26a1" },
        { "latin1", 30, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square24, "fe3c63b13e3f488aaafae987f6efca82d9873d4e15b5b658a44bf1449aef5010" },
        { "latin1", 90, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square40, "861e492e1a2cef7a5f3bc27a28448925a240ba8d21c9187782a16b18e933ea76" },
        { "mixed", 6, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square14, "2e37128e3ea14d116e91f68d77918c8603c72381ed3834fd8c19b2f55ca107b4" },
        { "mixed", 30, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square22, "95f7b320bc695026758b8ac50984f89a7b267fed12f64fb7ad3f0b7bb9d64896" },
        { "mixed", 90, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Auto, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Square36, "96c8871b0e854589a860bb95bac620a8cac603d7ab7b0d929bc3bb5ea42e0a05" },
        { "upper", 5, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Rectangle, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Rectangle8x18, "200f67a12d4cf01ca9fce8f642ddfe08efca2ac4ee4e6391da797ea9d74dd006" },
        { "upper", 20, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Rectangle, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Rectangle12x26, "177937227fc9b1cd5afb2079ccbd8c07842bcfd50ab8600e99c6bcb79d76e955" },
        { "upper", 45, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.Rectangle, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Rectangle16x36, "373d4267fcd2fc2d2192b7d627043ac919c5da181f7ed9bfa37b0ebf23441d97" },
        { "upper", 5, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.RectangleExtended, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Rectangle8x18, "200f67a12d4cf01ca9fce8f642ddfe08efca2ac4ee4e6391da797ea9d74dd006" },
        { "upper", 20, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.RectangleExtended, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Rectangle12x26, "177937227fc9b1cd5afb2079ccbd8c07842bcfd50ab8600e99c6bcb79d76e955" },
        { "upper", 45, DataMatrixEncodingMode.Auto, DataMatrixSymbolShape.RectangleExtended, DataMatrixSymbolSize.Auto, DataMatrixSymbolSize.Rectangle16x36, "373d4267fcd2fc2d2192b7d627043ac919c5da181f7ed9bfa37b0ebf23441d97" },
    };

    [Theory]
    [MemberData(nameof(Symbols))]
    public void MatchesTheDecodedReference(
        string kind,
        int length,
        DataMatrixEncodingMode mode,
        DataMatrixSymbolShape shape,
        DataMatrixSymbolSize size,
        DataMatrixSymbolSize expectedSize,
        string expectedHash)
    {
        var symbol = DataMatrixEncoder.Encode(Pattern(kind, length), mode, shape, false, size);

        Assert.Equal(expectedSize, symbol.SymbolSize);
        Assert.Equal(expectedHash, Convert.ToHexStringLower(SHA256.HashData(Encoding.ASCII.GetBytes(Flatten(symbol)))));
    }

    /// <summary>A value of the given kind and length, repeating a sample string.</summary>
    internal static string Pattern(string kind, int length)
    {
        var source = kind switch
        {
            "digits" => "0123456789",
            "upper" => "ABCDEFGHIJKLMNOPQRSTUVWXYZ 0123456789",
            "lower" => "the quick brown fox jumps over the lazy dog 0123456789 ",
            "x12" => "ABC*DEF>GHI\r0123456789 ",
            "edifact" => "ABC:DEF;GHI<JKL=MNO?PQR@STU[VWX]YZ^",
            "latin1" => "café crème brûlée © ÿ\u0080",
            "mixed" => "Order #4471-B: 12 x Widget (blue) @ €9.99; ship 2026-12-17\r\n",
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };

        var builder = new StringBuilder(length);
        while (builder.Length < length)
        {
            builder.Append(source);
        }

        return builder.ToString(0, length);
    }

    internal static string Flatten(DataMatrixSymbol symbol)
    {
        var builder = new StringBuilder(symbol.Rows * symbol.Columns);
        for (var y = 0; y < symbol.Rows; y++)
        {
            for (var x = 0; x < symbol.Columns; x++)
            {
                builder.Append(symbol[x, y] ? '1' : '0');
            }
        }

        return builder.ToString();
    }
}
