using SixLabors.Fonts;
using WebApplicationAPI.CreatPictures;

namespace WebApplicationAPI
{
    /// <summary>
    /// BILI Fonts类
    /// </summary>
    public class BiliFonts
    {
        /// <summary>
        /// Emjoy 21号字体
        /// </summary>
        public static Font FontEmjoy21
        {
            get
            {
                return SystemFonts.CreateFont(CreatBiliTools.FontEmjoy, 21);
            }
        }

        /// <summary>
        /// Emjoy 30号字体
        /// </summary>
        public static Font FontEmjoy30
        {
            get
            {
                return SystemFonts.CreateFont(CreatBiliTools.FontEmjoy, 30);
            }
        }

        /// <summary>
        /// Emjoy 25号字体
        /// </summary>
        public static Font FontEmjoy25
        {
            get
            {
                return SystemFonts.CreateFont(CreatBiliTools.FontEmjoy, 25);
            }
        }

        /// <summary>
        /// Emjoy 50号字体
        /// </summary>
        public static Font FontEmjoy50
        {
            get
            {
                return SystemFonts.CreateFont(CreatBiliTools.FontEmjoy, 50);
            }
        }

        /// <summary>
        /// Emjoy 100号字体
        /// </summary>
        public static Font FontEmjoy100
        {
            get
            {
                return SystemFonts.CreateFont(CreatBiliTools.FontEmjoy, 100);
            }
        }

        /// <summary>
        /// Emjoy 20号字体
        /// </summary>
        public static Font FontEmjoy20
        {
            get
            {
                return SystemFonts.CreateFont(CreatBiliTools.FontEmjoy, 20);
            }
        }

        /// <summary>
        /// 斜体
        /// </summary>
        public static Font FontNameItalic50
        {
            get
            {
                return SystemFonts.CreateFont(CreatBiliTools.FontNameItalic, 50);
            }
        }

        /// <summary>
        /// 斜体
        /// </summary>
        public static Font FontNameItalic45
        {
            get
            {
                return SystemFonts.CreateFont(CreatBiliTools.FontNameItalic, 45);
            }
        }

        /// <summary>
        /// 斜体
        /// </summary>
        public static Font FontNameItalic40
        {
            get
            {
                return SystemFonts.CreateFont(CreatBiliTools.FontNameItalic, 40);
            }
        }

        /// <summary>
        /// 斜体
        /// </summary>
        public static Font FontNameItalic60
        {
            get
            {
                return SystemFonts.CreateFont(CreatBiliTools.FontNameItalic, 60);
            }
        }

        /// <summary>
        /// 斜体
        /// </summary>
        public static Font FontNameItalic100
        {
            get
            {
                return SystemFonts.CreateFont(CreatBiliTools.FontNameItalic, 100);
            }
        }

        /// <summary>
        /// 斜体
        /// </summary>
        public static Font FontNameItalic120
        {
            get
            {
                return SystemFonts.CreateFont(CreatBiliTools.FontNameItalic, 120);
            }
        }

        /// <summary>
        /// 斜体
        /// </summary>
        public static Font FontNameItalic160
        {
            get
            {
                return SystemFonts.CreateFont(CreatBiliTools.FontNameItalic, 160);
            }
        }

        /// <summary>
        /// JP 60号字体
        /// </summary>
        public static Font FontNscs60
        {
            get
            {
                return new Font(new FontCollection().Add(@$"{CreatBiliTools.Path}/Font/Font.ttf"), 60);
            }
        }

        /// <summary>
        /// JP 30号字体
        /// </summary>
        public static Font FontNscs30 {
            get
            {
                return new Font(new FontCollection().Add(@$"{CreatBiliTools.Path}/Font/Font.ttf"), 30);
            }
        }

        /// <summary>
        /// JP 48号字体
        /// </summary>
        public static Font FontNscs48
        {
            get
            {
                return new Font(new FontCollection().Add(@$"{CreatBiliTools.Path}/Font/Font.ttf"), 48);
            }
        }

        /// <summary>
        /// JP 48号字体
        /// </summary>
        public static Font FontNscs40
        {
            get
            {
                return new Font(new FontCollection().Add(@$"{CreatBiliTools.Path}/Font/Font.ttf"), 40);
            }
        }

        /// <summary>
        /// JP 20号字体
        /// </summary>
        public static Font FontNscs20 {
            get
            {
                return new Font(new FontCollection().Add(@$"{CreatBiliTools.Path}/Font/Font.ttf"), 20);
            }
        }

        /// <summary>
        /// JP 21号字体
        /// </summary>
        public static Font FontNscs21 {
            get
            {
                return new Font(new FontCollection().Add(@$"{CreatBiliTools.Path}/Font/Font.ttf"), 21);
            }
        }
    }
}
