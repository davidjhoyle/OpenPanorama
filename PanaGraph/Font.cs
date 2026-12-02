using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


using SkiaSharp;

namespace PanaGraph
{
    public class Font
    {
        public SKFont me;

        public Font(FontFamily family, float emSize, FontStyle style)
        {
            SKFontStyle fontstyle = SKFontStyle.Normal;

            if (style.HasFlag(FontStyle.Bold))
            {
                fontstyle = SKFontStyle.Bold;
            }

            if (style.HasFlag(FontStyle.Italic))
            {
                fontstyle = SKFontStyle.Italic;
            }

            if (style.HasFlag(FontStyle.Bold) && style.HasFlag(FontStyle.Italic))
            {
                fontstyle = SKFontStyle.BoldItalic;
            }

            SKTypeface fonttype = SKTypeface.FromFamilyName("SansSerif", fontstyle);
            me = new SKFont(fonttype, (float)( emSize ));
        }
    }
}
