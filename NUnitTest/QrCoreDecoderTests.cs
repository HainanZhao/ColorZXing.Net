using System.Collections.Generic;
using ColorZXing.QrCore;
using NUnit.Framework;
using ZXing;
using ZXing.Common;
using ZXing.QrCode;

namespace NUnitTest
{
    [TestFixture]
    [NonParallelizable]
    public class QrCoreDecoderTests
    {
        private static BitMatrix Encode(string value, string ec = "M", int mask = -1)
            => Encode(value, ec, mask, 0, true);

        private static BitMatrix Encode(string value, string ec, int mask, int version, bool utf8 = true)
        {
            var hints = new Dictionary<EncodeHintType, object>
            {
                [EncodeHintType.MARGIN] = 0,
                [EncodeHintType.NO_PADDING] = true,
                [EncodeHintType.ERROR_CORRECTION] = ec
            };
            if (utf8) hints[EncodeHintType.CHARACTER_SET] = "UTF-8";
            if (mask >= 0) hints[EncodeHintType.QR_MASK_PATTERN] = mask;
            if (version > 0) hints[EncodeHintType.QR_VERSION] = version;
            return new QRCodeWriter().encode(value, BarcodeFormat.QR_CODE, 0, 0, hints);
        }

        [TestCase("01234567890123456789", 0)]
        [TestCase("HELLO WORLD 1234", 3)]
        [TestCase("Color QR café 🚀", 6)]
        public void DecodesWriterMatrix(string text, int mask)
        {
            var result = QrCoreDecoder.Decode(Encode(text, "Q", mask));
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Text, Is.EqualTo(text));
        }

        [Test]
        public void CorrectsCorruptedModules()
        {
            var matrix = Encode("error correction survives", "H", 4);
            matrix.flip(22, 22);
            matrix.flip(23, 23);
            var result = QrCoreDecoder.Decode(matrix);
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Text, Is.EqualTo("error correction survives"));
            Assert.That(result.ErrorsCorrected, Is.GreaterThan(0));
        }


    }
}
