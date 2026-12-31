using Frameset.Core.Exceptions;
using System.Text;

namespace Frameset.Office.Excel.Element
{
    public class ImageType
    {
        public string Extension
        {
            get; internal set;
        }
        public string ContentType
        {
            get; internal set;
        }
        public bool Vector
        {
            get; internal set;
        }
        internal ImageType(string extension, string contentType, bool vector)
        {
            Extension = extension;
            ContentType = contentType;
            Vector = vector;
        }
        public static readonly ImageType PNG = new("png", "image/png", false);
        public static readonly ImageType JPEG = new("jpeg", "image/jpeg", false);
        public static readonly ImageType GIF = new("gif", "image/gif", false);
        public static readonly ImageType SVG = new("svg", "image/svg+xml", true);

        public static ImageType FromBytes(byte[] data)
        {
            if (data[0] == (byte)0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47
                && data[4] == 0x0D && data[5] == 0x0A && data[6] == 0x1A && data[7] == 0x0A)
            {
                return PNG;
            }
            if (data[0] == (byte)0xFF && data[1] == (byte)0xD8 && data[2] == (byte)0xFF)
            {
                return JPEG;
            }
            if (data[0] == 0x47 && data[1] == 0x49 && data[2] == 0x46 && data[3] == 0x38)
            {
                return GIF;
            }
            string header = Encoding.UTF8.GetString(data);
            if (header.Contains("<svg") || (header.Contains("<?xml") && header.Contains("<svg")))
            {
                return SVG;
            }
            throw new IllegalArgumentException("Unsupported image format. Supported formats: PNG, JPEG, GIF, SVG");
        }

    }
}
