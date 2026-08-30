using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace HowToFish.Karambit
{
    internal static class KarambitThumbnail
    {
        private const string ResourceName = "HowToFish.Karambit.Assets.Icon";
        private static Texture2D _thumbnail;

        internal static Texture2D Get()
        {
            if (_thumbnail) return _thumbnail;
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName))
            {
                if (stream == null) throw new InvalidDataException("Embedded Karambit thumbnail is missing.");
                byte[] bytes = new byte[stream.Length];
                int offset = 0;
                while (offset < bytes.Length)
                {
                    int read = stream.Read(bytes, offset, bytes.Length - offset);
                    if (read == 0) throw new EndOfStreamException();
                    offset += read;
                }
                _thumbnail = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                _thumbnail.name = "Karambit selector thumbnail";
                _thumbnail.hideFlags = HideFlags.DontSave;
                ImageConversion.LoadImage(_thumbnail, bytes, false);
                _thumbnail.wrapMode = TextureWrapMode.Clamp;
                _thumbnail.filterMode = FilterMode.Bilinear;
                return _thumbnail;
            }
        }
    }
}
