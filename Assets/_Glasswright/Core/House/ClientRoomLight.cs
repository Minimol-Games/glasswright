using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C04, C07 · a luz do cômodo do cliente em cada hora do dia, nas intensidades do three.js (a view divide por pi).
    /// HTML: Wo() com a tabela O_; a cozinha é mais clara até a revelação (v9.3.1 #5). A luz do sol com a janela acesa
    /// tem tabela própria (<c>WindowRevealView</c>).
    /// </summary>
    public static class ClientRoomLight
    {
        /// <summary>O cômodo que ganha mais luz antes da revelação (HTML: H.room === "cozinha").</summary>
        public const string BrighterRoom = "cozinha";

        // HTML: O_[hora].az, el, oven e pane.
        private static readonly double2[] SunDirections =
        {
            new double2(-40, 37), new double2(15, 36), new double2(-12, 42),
        };

        private static readonly double[] Ovens = { 0.5, 0.6, 5 };

        private static readonly double[] Panes = { 1.3, 1.3, 0.22 };

        /// <summary>O azimute e a elevação do sol, em graus.</summary>
        public static double2 SunDirection(int hour) => SunDirections[HouseHour.Wrap(hour)];

        /// <summary>A claridade que entra pela janela quebrada. HTML: 5 · 1,5, ou 1,2 · 2 à noite.</summary>
        public static double Sun(int hour) => IsNight(hour) ? 1.2 * 2 : 5 * 1.5;

        /// <summary>A luz do céu no cômodo, antes da revelação. HTML: H.hemi.</summary>
        public static double Sky(int hour, ClientRoomMode mode, string room)
        {
            var sky = IsNight(hour) ? 0.22 : 0.7;
            if (mode == ClientRoomMode.Visit) sky *= 2.6;
            else if (mode == ClientRoomMode.Covered) sky *= 1.25;
            return room == BrighterRoom ? sky * 1.6 : sky;
        }

        /// <summary>O rebote quente do forno, só na cozinha e até a revelação. HTML: H.bounce ≥ 2,2 · k.</summary>
        public static double Bounce(ClientRoomMode mode, string room) =>
            room == BrighterRoom && mode != ClientRoomMode.Revealed ? 2.2 : 0;

        /// <summary>O fogo do cômodo: forno, lareira ou velas. HTML: H.ovenL.</summary>
        public static double Fire(int hour, ClientRoomMode mode, string room) =>
            Ovens[HouseHour.Wrap(hour)] + (room == BrighterRoom && mode != ClientRoomMode.Revealed ? 0.5 : 0);

        /// <summary>A cor da boca do fogo, linear; à noite passa de 1. HTML: H.ovenMat.color.setRGB(…).</summary>
        public static double3 Ember(int hour)
        {
            var oven = Ovens[HouseHour.Wrap(hour)];
            return new double3(0.1 + oven * 0.28, 0.08 + oven * 0.1, 0.07 + oven * 0.02);
        }

        /// <summary>O céu atrás do vão, em cor linear; de dia passa de 1. HTML: H.backdrop.color.setRGB(…).</summary>
        public static double3 Backdrop(int hour) => Panes[HouseHour.Wrap(hour)] * new double3(1.2, 1.2, 1.25);

        private static bool IsNight(int hour) => HouseHour.Wrap(hour) == HouseHour.Night;
    }
}
