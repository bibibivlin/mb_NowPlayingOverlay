using System;
using System.IO;
using System.Xml.Serialization;

namespace MusicBeePlugin
{
    public enum OverlayPosition
    {
        LeftCenter = 0,
        RightCenter = 1,
        TopCenter = 2,
        BottomCenter = 3,
        Center = 4
    }

    public class PluginSettings
    {
        public OverlayPosition Position { get; set; }
        public string FontName { get; set; }
        public int FontSize { get; set; }
        public int CoverSize { get; set; }
        public int FadeInMs { get; set; }
        public int ShowDurationMs { get; set; }
        public int FadeOutMs { get; set; }
        public bool Enabled { get; set; }

        public PluginSettings()
        {
            Position = OverlayPosition.LeftCenter;
            FontName = "Segoe UI";
            FontSize = 16;
            CoverSize = 200;
            FadeInMs = 500;
            ShowDurationMs = 4000;
            FadeOutMs = 500;
            Enabled = true;
        }

        public static PluginSettings Load(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
                    {
                        XmlSerializer serializer = new XmlSerializer(typeof(PluginSettings));
                        return (PluginSettings)serializer.Deserialize(fs);
                    }
                }
            }
            catch (Exception)
            {
            }
            return new PluginSettings();
        }

        public void Save(string filePath)
        {
            try
            {
                string dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                string tempPath = filePath + ".tmp";
                using (FileStream fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write))
                {
                    XmlSerializer serializer = new XmlSerializer(typeof(PluginSettings));
                    serializer.Serialize(fs, this);
                }
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
                File.Move(tempPath, filePath);
            }
            catch (Exception)
            {
            }
        }
    }
}
