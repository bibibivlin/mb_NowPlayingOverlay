using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace MusicBeePlugin
{
    public static class OverlayRenderer
    {
        public static Bitmap Render(Image coverArt, string title, string artist, PluginSettings settings)
        {
            int coverSize = settings.CoverSize;
            int fontSize = settings.FontSize;
            int textSpacing = 8;
            int coverTextGap = 12;

            string safeTitle = title ?? "";
            string safeArtist = artist ?? "";

            Font titleFont = null;
            Font artistFont = null;

            try
            {
                titleFont = new Font(settings.FontName, fontSize, FontStyle.Bold, GraphicsUnit.Point);
                artistFont = new Font(settings.FontName, fontSize, FontStyle.Regular, GraphicsUnit.Point);

                SizeF titleSize;
                SizeF artistSize;
                using (Bitmap measureBmp = new Bitmap(1, 1))
                using (Graphics measureG = Graphics.FromImage(measureBmp))
                {
                    titleSize = measureG.MeasureString(safeTitle, titleFont);
                    artistSize = measureG.MeasureString(safeArtist, artistFont);
                }

                int textWidth = (int)Math.Ceiling(Math.Max(titleSize.Width, artistSize.Width));
                int windowWidth = Math.Max(coverArt == null ? 0 : coverSize, textWidth);
                int textHeight = (int)Math.Ceiling(titleSize.Height + artistSize.Height + textSpacing);
                int windowHeight = coverSize + coverTextGap + textHeight;

                if (coverArt == null)
                {
                    windowHeight = textHeight;
                }

                if (windowWidth < 1) windowWidth = 1;
                if (windowHeight < 1) windowHeight = 1;

                Bitmap bitmap = new Bitmap(windowWidth, windowHeight, System.Drawing.Imaging.PixelFormat.Format32bppArgb);

                using (Graphics g = Graphics.FromImage(bitmap))
                {
                    g.CompositingQuality = CompositingQuality.HighQuality;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

                    int yOffset = 0;

                    if (coverArt != null)
                    {
                        int coverX = (windowWidth - coverSize) / 2;
                        Image scaledCover = ResizeImage(coverArt, coverSize, coverSize);
                        g.DrawImage(scaledCover, coverX, 0, coverSize, coverSize);
                        scaledCover.Dispose();
                        yOffset = coverSize + coverTextGap;
                    }

                    int titleX = (windowWidth - (int)titleSize.Width) / 2;
                    int artistX = (windowWidth - (int)artistSize.Width) / 2;
                    int artistY = (int)(yOffset + titleSize.Height + textSpacing);

                    using (Brush shadowBrush = new SolidBrush(Color.FromArgb(128, 0, 0, 0)))
                    {
                        g.DrawString(safeTitle, titleFont, shadowBrush, titleX + 1, yOffset + 1);
                        g.DrawString(safeArtist, artistFont, shadowBrush, artistX + 1, artistY + 1);
                    }

                    g.DrawString(safeTitle, titleFont, Brushes.White, titleX, yOffset);
                    g.DrawString(safeArtist, artistFont, Brushes.White, artistX, artistY);
                }

                return bitmap;
            }
            finally
            {
                if (titleFont != null) titleFont.Dispose();
                if (artistFont != null) artistFont.Dispose();
            }
        }

        private static Image ResizeImage(Image image, int width, int height)
        {
            Bitmap result = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(result))
            {
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.DrawImage(image, 0, 0, width, height);
            }
            return result;
        }
    }
}
