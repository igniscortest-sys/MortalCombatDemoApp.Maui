namespace MKDemoApp.Helpers;

public static partial class Constants
{
    public static class Images
    {
        // Resizetizer keeps the .jpg extension for resized JPEG sources (net10.0), so reference it as-is.
        public const string BackboardBackground = "backboard_background.jpg";
        public const string Ermak = "mk_ermak.png";
        public const string ErronBlack = "mk_erron_black.png";
        public const string JohnnyCage = "mk_johnny_cage.png";
        public const string Kano = "mk_kano.png";
        public const string Kenshi = "mk_kenshi.png";
        public const string Kitana = "mk_kitana.png";
        public const string KungLao = "mk_kung_lao.png";
        public const string LiuKang = "mk_liu_kang.png";
        public const string QuanChi = "mk_quan_chi.png";
        public const string Raiden = "mk_raiden.png";
        public const string Scorpion = "mk_scorpion.png";
        public const string SubZero = "mk_sub_zero.png";
        public const string Logo = "mk_logo.png";
        public const string Logo2 = "mk_logo_2.png";

        /// <summary>Images of the character carousel (decoded ahead of time on iOS, see CachedFileImageSourceService).</summary>
        public static readonly string[] Carousel =
        [
            BackboardBackground, Scorpion, SubZero, JohnnyCage, ErronBlack, Raiden, QuanChi, LiuKang, KungLao,
            Kitana, Kenshi, Kano, Ermak
        ];
    }
}
