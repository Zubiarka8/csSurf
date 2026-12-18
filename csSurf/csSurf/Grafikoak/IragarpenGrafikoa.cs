using System.Globalization;
using csSurf.Models;

namespace csSurf.Grafikoak;

/// <summary>
/// GraphicsView-aren gainean Canvas bidez iragarpenaren grafikoa marrazten du: egun-bandak,
/// olatuaren kurba (ezkerreko ardatza, m), olatu luzearen lerroa, itsas maila (eskuineko ardatza, m),
/// itsasgora/itsasbehera markatzaileak eta "orain" eta hautatutako orduaren lerro bertikalak.
/// </summary>
public class IragarpenGrafikoa : IDrawable
{
    private static readonly Color OlatuKolorea = Color.FromArgb("#1C9AD6");
    private static readonly Color OlatuLuzeKolorea = Color.FromArgb("#0B3C5D");
    private static readonly Color MareaKolorea = Color.FromArgb("#2A9D8F");
    private static readonly Color OrainKolorea = Color.FromArgb("#E63946");
    private static readonly Color HautapenKolorea = Color.FromArgb("#F59E0B");
    private static readonly Color SaretaKolorea = Color.FromArgb("#E3EAF2");
    private static readonly Color EgunBandaKolorea = Color.FromArgb("#F5F8FB");
    private static readonly Color TestuKolorea = Color.FromArgb("#5B6B7C");

    private RectF _azkenArea;

    /// <summary>
    /// Marraztu beharreko orduz orduko datuak.
    /// </summary>
    public List<OrdukoDatua> Datuak { get; set; } = new();

    /// <summary>
    /// Marraztu beharreko itsasgora eta itsasbeherak.
    /// </summary>
    public List<MareaGertaera> Mareak { get; set; } = new();

    /// <summary>
    /// Uneko orduaren indizea Datuak zerrendan ("orain" lerroa).
    /// </summary>
    public int OraingoIndizea { get; set; } = -1;

    /// <summary>
    /// Erabiltzaileak hautatutako orduaren indizea (-1 hautapenik ez badago).
    /// </summary>
    public int HautatutakoIndizea { get; set; } = -1;

    /// <summary>
    /// GraphicsView-k birmarraztu behar duen bakoitzean deitzen den metodoa.
    /// Grafikoaren atal guztiak ordenan marrazten ditu (atzetik aurrera).
    /// </summary>
    /// <param name="canvas">Marrazteko oihala.</param>
    /// <param name="dirtyRect">Marraztu beharreko eremua.</param>
    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        // Atzealdea (txartelaren kolore bera)
        canvas.FillColor = Colors.White;
        canvas.FillRectangle(dirtyRect);

        // Bi ordu baino gutxirekin ezin da kurbarik marraztu: mezua erakutsi eta atera
        if (Datuak.Count < 2)
        {
            canvas.FontColor = TestuKolorea;
            canvas.FontSize = 14;
            canvas.DrawString("Ez dago daturik grafikoa marrazteko", dirtyRect, HorizontalAlignment.Center, VerticalAlignment.Center);
            return;
        }

        // Grafiko-eremua (ardatzen testuentzako eta legendarentzako marjinak utzita)
        var area = new RectF(dirtyRect.X + 52, dirtyRect.Y + 40, dirtyRect.Width - 110, dirtyRect.Height - 72);
        _azkenArea = area;

        // Eskalak kalkulatu
        double olatuMax = Datuak.Max(d => Math.Max(d.OlatuAltuera ?? 0, d.OlatuLuzeAltuera ?? 0));
        olatuMax = Math.Max(1, Math.Ceiling(olatuMax * 2) / 2 + 0.5);

        var mailak = Datuak.Where(d => d.ItsasMaila.HasValue).Select(d => d.ItsasMaila!.Value).ToList();
        bool mareaDago = mailak.Count > 1;
        double mareaMin = mareaDago ? mailak.Min() : 0;
        double mareaMax = mareaDago ? mailak.Max() : 1;
        // Maila guztiak berdinak badira, tarte txiki bat ezarri zatiketa zeroz ez egiteko
        if (mareaMax - mareaMin < 0.1) mareaMax = mareaMin + 0.1;

        MarraztuEgunak(canvas, area);
        MarraztuSareta(canvas, area, olatuMax, mareaDago, mareaMin, mareaMax);
        MarraztuOlatuak(canvas, area, olatuMax);
        // Marea-daturik ez badago (lehorreko lekuak), marea ez da marrazten
        if (mareaDago) MarraztuMarea(canvas, area, mareaMin, mareaMax);
        MarraztuLerroBertikalak(canvas, area, olatuMax);
        MarraztuLegenda(canvas, dirtyRect, mareaDago);
    }

    /// <summary>
    /// Ordu-indize bat (zatikiarekin) X koordenatu bihurtzen du.
    /// </summary>
    /// <param name="area">Grafiko-eremua.</param>
    /// <param name="indizea">Orduaren indizea (adib. 12.5 = 12:30).</param>
    /// <returns>X koordenatua pixeletan.</returns>
    private float X(RectF area, double indizea) =>
        area.Left + (float)(indizea / (Datuak.Count - 1)) * area.Width;

    /// <summary>
    /// Olatu-altuera bat Y koordenatu bihurtzen du (ezkerreko ardatza).
    /// </summary>
    /// <param name="area">Grafiko-eremua.</param>
    /// <param name="metroak">Altuera metrotan.</param>
    /// <param name="max">Ardatzaren balio maximoa.</param>
    /// <returns>Y koordenatua pixeletan.</returns>
    private static float YOlatu(RectF area, double metroak, double max) =>
        area.Bottom - (float)(metroak / max) * area.Height;

    /// <summary>
    /// Itsas maila bat Y koordenatu bihurtzen du (eskuineko ardatza).
    /// Goian eta behean %10eko tartea uzten da kurba ez mozteko.
    /// </summary>
    /// <param name="area">Grafiko-eremua.</param>
    /// <param name="maila">Itsas maila metrotan.</param>
    /// <param name="min">Maila minimoa.</param>
    /// <param name="max">Maila maximoa.</param>
    /// <returns>Y koordenatua pixeletan.</returns>
    private static float YMarea(RectF area, double maila, double min, double max) =>
        area.Bottom - area.Height * 0.1f - (float)((maila - min) / (max - min)) * area.Height * 0.8f;

    /// <summary>
    /// Data bat Datuak zerrendako indize zatiki bihurtzen du (lehen ordutik
    /// igarotako orduak), mareak bezalako ordu ez-osoak kokatzeko.
    /// </summary>
    /// <param name="data">Bihurtu beharreko data.</param>
    /// <returns>Indize zatikia.</returns>
    private double IndizeaDatatik(DateTime data) => (data - Datuak[0].Ordua).TotalHours;

    /// <summary>
    /// Pantailako X posizio bat (ukipena) ordu-indize bihurtzen du.
    /// </summary>
    /// <param name="x">Ukipenaren X koordenatua GraphicsView-n.</param>
    /// <returns>Orduaren indizea, edo -1 grafikotik kanpo badago.</returns>
    public int IndizeaPosiziotik(float x)
    {
        // Daturik edo azken marrazketarik ez badago, ez dago zer hautatu
        if (Datuak.Count < 2 || _azkenArea.Width <= 0) return -1;
        // Grafikoaren eremutik kanpo ukitu bada, ez da ordurik hautatzen (5 px-eko tartea ukitzea errazteko)
        if (x < _azkenArea.Left - 5 || x > _azkenArea.Right + 5) return -1;

        double proportzioa = (x - _azkenArea.Left) / _azkenArea.Width;
        return Math.Clamp((int)Math.Round(proportzioa * (Datuak.Count - 1)), 0, Datuak.Count - 1);
    }

    /// <summary>
    /// Puntu-zerrenda bat kurba leun bihurtzen du (Catmull-Rom kurbak Bezier
    /// kubiko gisa) eta bidean gehitzen du.
    /// </summary>
    /// <param name="bidea">Puntuak gehitu beharreko bidea.</param>
    /// <param name="puntuak">Lotu beharreko puntuak, ordenan.</param>
    /// <param name="hasieratu">True bada, lehen puntura MoveTo egiten da; bestela LineTo.</param>
    private static void GehituKurbaLeuna(PathF bidea, IReadOnlyList<PointF> puntuak, bool hasieratu)
    {
        // Punturik ez badago, ez dago ezer marrazterik
        if (puntuak.Count == 0) return;

        // Bidea hasi behar bada, lehen puntuan jarri; bestela lehengo bideari lotu
        if (hasieratu) bidea.MoveTo(puntuak[0]);
        else bidea.LineTo(puntuak[0]);

        // Puntu bikote bakoitzeko kurba bat, ondoko puntuak kontuan hartuta leuna izan dadin
        for (int i = 0; i < puntuak.Count - 1; i++)
        {
            // Aurreko eta hurrengo puntuak erabili kurbaren norabidea kalkulatzeko
            var p0 = puntuak[Math.Max(i - 1, 0)];
            var p1 = puntuak[i];
            var p2 = puntuak[i + 1];
            var p3 = puntuak[Math.Min(i + 2, puntuak.Count - 1)];

            var k1 = new PointF(p1.X + (p2.X - p0.X) / 6f, p1.Y + (p2.Y - p0.Y) / 6f);
            var k2 = new PointF(p2.X - (p3.X - p1.X) / 6f, p2.Y - (p3.Y - p1.Y) / 6f);
            bidea.CurveTo(k1, k2, p2);
        }
    }

    /// <summary>
    /// Testu laburra pilula biribildu baten barruan marrazten du (etiketak).
    /// </summary>
    /// <param name="canvas">Marrazteko oihala.</param>
    /// <param name="testua">Erakutsi beharreko testua.</param>
    /// <param name="erdiaX">Pilularen erdiko X koordenatua.</param>
    /// <param name="y">Pilularen goiko Y koordenatua.</param>
    /// <param name="atzealdea">Pilularen kolorea.</param>
    /// <param name="testuKolorea">Testuaren kolorea.</param>
    private static void MarraztuPilula(ICanvas canvas, string testua, float erdiaX, float y, Color atzealdea, Color testuKolorea)
    {
        float zabalera = testua.Length * 6.2f + 14;
        canvas.FillColor = atzealdea;
        canvas.FillRoundedRectangle(erdiaX - zabalera / 2, y, zabalera, 18, 9);
        canvas.FontColor = testuKolorea;
        canvas.FontSize = 10;
        canvas.DrawString(testua, erdiaX - zabalera / 2, y, zabalera, 18, HorizontalAlignment.Center, VerticalAlignment.Center);
    }

    /// <summary>
    /// Egun bakoitzeko banda (txandakatuta) eta beheko egun-izenak marrazten ditu.
    /// </summary>
    /// <param name="canvas">Marrazteko oihala.</param>
    /// <param name="area">Grafiko-eremua.</param>
    private void MarraztuEgunak(ICanvas canvas, RectF area)
    {
        // Egun bakoitzaren hasierako indizeak bildu
        var hasierak = new List<int>();
        // Egun bakoitzaren lehen orduaren indizea bildu (lehena eta gauerdiak)
        for (int i = 0; i < Datuak.Count; i++)
            if (i == 0 || Datuak[i].Ordua.Hour == 0) hasierak.Add(i);

        canvas.FontSize = 11;
        // Egun bakoitzeko banda bat: bere hasieratik hurrengoaren hasierara
        for (int k = 0; k < hasierak.Count; k++)
        {
            int hasiera = hasierak[k];
            int amaiera = k + 1 < hasierak.Count ? hasierak[k + 1] : Datuak.Count - 1;
            float x1 = X(area, hasiera), x2 = X(area, amaiera);

            // Egun bikoitiek atzealde leuna dute, egunak bereizteko
            if (k % 2 == 1)
            {
                canvas.FillColor = EgunBandaKolorea;
                canvas.FillRectangle(x1, area.Top, x2 - x1, area.Height);
            }

            // Egunaren izena bandaren erdian, behean
            canvas.FontColor = TestuKolorea;
            canvas.DrawString(Datuak[hasiera].EgunTestua, (x1 + x2) / 2 - 40, area.Bottom + 8, 80, 14, HorizontalAlignment.Center, VerticalAlignment.Top);
        }
    }

    /// <summary>
    /// Lerro horizontal leunen sareta eta bi ardatzetako balioak marrazten ditu.
    /// </summary>
    /// <param name="canvas">Marrazteko oihala.</param>
    /// <param name="area">Grafiko-eremua.</param>
    /// <param name="olatuMax">Olatu-ardatzaren balio maximoa.</param>
    /// <param name="mareaDago">Marea-daturik dagoen.</param>
    /// <param name="mareaMin">Itsas maila minimoa.</param>
    /// <param name="mareaMax">Itsas maila maximoa.</param>
    private static void MarraztuSareta(ICanvas canvas, RectF area, double olatuMax, bool mareaDago, double mareaMin, double mareaMax)
    {
        canvas.StrokeColor = SaretaKolorea;
        canvas.StrokeSize = 1;
        canvas.StrokeDashPattern = new float[] { 4, 4 };
        canvas.FontSize = 10;

        // Ezkerreko ardatza: olatuak, 0.5 m-ko tarteka
        canvas.FontColor = TestuKolorea;
        // Lerro bat 0,5 m bakoitzeko
        for (double m = 0; m <= olatuMax + 0.001; m += 0.5)
        {
            float y = YOlatu(area, m, olatuMax);
            canvas.DrawLine(area.Left, y, area.Right, y);
            canvas.DrawString(m.ToString("0.0", CultureInfo.InvariantCulture) + " m", area.Left - 48, y - 6, 42, 12, HorizontalAlignment.Right, VerticalAlignment.Center);
        }
        canvas.StrokeDashPattern = null;

        // Oinarri-lerroa
        canvas.StrokeColor = Color.FromArgb("#C5D3E0");
        canvas.DrawLine(area.Left, area.Bottom, area.Right, area.Bottom);

        // Eskuineko ardatza: marea (gutxienekoa, erdikoa eta gehienekoa)
        if (mareaDago)
        {
            canvas.FontColor = MareaKolorea;
            // Marea-ardatzean hiru balio: gutxiena, erdikoa eta gehiena
            foreach (double maila in new[] { mareaMin, (mareaMin + mareaMax) / 2, mareaMax })
            {
                float y = YMarea(area, maila, mareaMin, mareaMax);
                canvas.DrawString(maila.ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture) + " m", area.Right + 8, y - 6, 50, 12, HorizontalAlignment.Left, VerticalAlignment.Center);
            }
        }
    }

    /// <summary>
    /// Olatuaren altuera (kurba leuna eta azpiko degradatua) eta olatu luzea (lerroa) marrazten ditu.
    /// </summary>
    /// <param name="canvas">Marrazteko oihala.</param>
    /// <param name="area">Grafiko-eremua.</param>
    /// <param name="olatuMax">Olatu-ardatzaren balio maximoa.</param>
    private void MarraztuOlatuak(ICanvas canvas, RectF area, double olatuMax)
    {
        // Olatuaren puntuak (daturik gabeko orduetan 0)
        var puntuak = Datuak.Select((d, i) => new PointF(X(area, i), YOlatu(area, d.OlatuAltuera ?? 0, olatuMax))).ToList();

        // Azalera: oinarritik hasi, kurba leuna eta oinarrira itzuli
        var azalera = new PathF();
        azalera.MoveTo(puntuak[0].X, area.Bottom);
        GehituKurbaLeuna(azalera, puntuak, false);
        azalera.LineTo(puntuak[^1].X, area.Bottom);
        azalera.Close();

        // Degradatu bertikala: goian urdin bizia, behean ia gardena
        var degradatua = new LinearGradientPaint
        {
            StartColor = OlatuKolorea.WithAlpha(0.55f),
            EndColor = OlatuKolorea.WithAlpha(0.04f),
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 1)
        };
        canvas.SetFillPaint(degradatua, area);
        canvas.FillPath(azalera);

        // Olatuaren goiko ertza (lerro lodia)
        var ertza = new PathF();
        GehituKurbaLeuna(ertza, puntuak, true);
        canvas.StrokeColor = OlatuKolorea;
        canvas.StrokeSize = 2.5f;
        canvas.StrokeLineJoin = LineJoin.Round;
        canvas.DrawPath(ertza);

        // Olatu luzearen lerroa (daturik gabeko orduetan lerroa eten)
        canvas.StrokeColor = OlatuLuzeKolorea;
        canvas.StrokeSize = 2;
        canvas.StrokeDashPattern = null;
        var olatuLuze = new PathF();
        var zatia = new List<PointF>();
        bool lehena = true;
        // Orduz ordu zeharkatu; amaieran ordu bat gehiago begiratzen da azken zatia ixteko
        for (int i = 0; i <= Datuak.Count; i++)
        {
            double? s = i < Datuak.Count ? Datuak[i].OlatuLuzeAltuera : null;
            // Balioa badago, zati jarraituari gehitu
            if (s is double balioa)
            {
                zatia.Add(new PointF(X(area, i), YOlatu(area, balioa, olatuMax)));
                continue;
            }
            // Zati bat amaitu da: kurba leun gisa gehitu
            if (zatia.Count > 1)
            {
                GehituKurbaLeuna(olatuLuze, zatia, true);
                lehena = false;
            }
            zatia.Clear();
        }
        // Olatu luzearen daturik izan bada, lerroa marraztu
        if (!lehena) canvas.DrawPath(olatuLuze);
    }

    /// <summary>
    /// Itsas mailaren kurba (lerro etena) eta itsasgora/itsasbehera markatzaileak marrazten ditu.
    /// </summary>
    /// <param name="canvas">Marrazteko oihala.</param>
    /// <param name="area">Grafiko-eremua.</param>
    /// <param name="min">Itsas maila minimoa.</param>
    /// <param name="max">Itsas maila maximoa.</param>
    private void MarraztuMarea(ICanvas canvas, RectF area, double min, double max)
    {
        // Mareako kurba (zati jarraituak bakarrik)
        canvas.StrokeColor = MareaKolorea;
        canvas.StrokeSize = 2;
        canvas.StrokeDashPattern = new float[] { 6, 4 };
        var kurba = new PathF();
        var zatia = new List<PointF>();
        // Orduz ordu zeharkatu; amaieran ordu bat gehiago begiratzen da azken zatia ixteko
        for (int i = 0; i <= Datuak.Count; i++)
        {
            double? m = i < Datuak.Count ? Datuak[i].ItsasMaila : null;
            // Balioa badago, zati jarraituari gehitu
            if (m is double maila)
            {
                zatia.Add(new PointF(X(area, i), YMarea(area, maila, min, max)));
                continue;
            }
            // Daturik ez dagoen tartea iritsi da: zatia kurba bihurtu (puntu bakarra ez da marrazten)
            if (zatia.Count > 1) GehituKurbaLeuna(kurba, zatia, true);
            zatia.Clear();
        }
        canvas.DrawPath(kurba);
        canvas.StrokeDashPattern = null;

        // Itsasgora eta itsasbeherak: puntu zuri-ertzduna eta ordua pilula batean
        foreach (var marea in Mareak)
        {
            double indizea = IndizeaDatatik(marea.Ordua);
            // Grafikoaren denbora-tartetik kanpoko mareak ez dira marrazten
            if (indizea < 0 || indizea > Datuak.Count - 1) continue;

            float x = X(area, indizea);
            float y = YMarea(area, marea.Altuera, min, max);
            canvas.FillColor = Colors.White;
            canvas.FillCircle(x, y, 5.5f);
            canvas.FillColor = marea.Kolorea;
            canvas.FillCircle(x, y, 4f);

            // Itsasgoraren ordua gainean, itsasbeherarena azpian
            float pilulaY = marea.Gora ? y - 26 : y + 8;
            MarraztuPilula(canvas, $"{marea.Ikonoa} {marea.OrduTestua}", x, pilulaY, marea.Kolorea.WithAlpha(0.14f), marea.Kolorea);
        }
    }

    /// <summary>
    /// "Orain" lerroa eta hautatutako orduaren lerroa (balioarekin) marrazten ditu.
    /// </summary>
    /// <param name="canvas">Marrazteko oihala.</param>
    /// <param name="area">Grafiko-eremua.</param>
    /// <param name="olatuMax">Olatu-ardatzaren balio maximoa.</param>
    private void MarraztuLerroBertikalak(ICanvas canvas, RectF area, double olatuMax)
    {
        // Orain: lerro gorri etena eta pilula goian
        if (OraingoIndizea >= 0 && OraingoIndizea < Datuak.Count)
        {
            float x = X(area, OraingoIndizea);
            canvas.StrokeColor = OrainKolorea;
            canvas.StrokeSize = 1.5f;
            canvas.StrokeDashPattern = new float[] { 3, 3 };
            canvas.DrawLine(x, area.Top, x, area.Bottom);
            canvas.StrokeDashPattern = null;
            MarraztuPilula(canvas, "Orain", x, area.Top - 22, OrainKolorea, Colors.White);
        }

        // Hautatutako ordua: lerro laranja, puntua kurban eta balioa pilulan
        if (HautatutakoIndizea >= 0 && HautatutakoIndizea < Datuak.Count && HautatutakoIndizea != OraingoIndizea)
        {
            var datua = Datuak[HautatutakoIndizea];
            float x = X(area, HautatutakoIndizea);
            canvas.StrokeColor = HautapenKolorea;
            canvas.StrokeSize = 2;
            canvas.DrawLine(x, area.Top, x, area.Bottom);

            // Olatuaren altuerarik badago, puntua kurban jarri
            if (datua.OlatuAltuera is double h)
            {
                float y = YOlatu(area, h, olatuMax);
                canvas.FillColor = Colors.White;
                canvas.FillCircle(x, y, 6.5f);
                canvas.FillColor = HautapenKolorea;
                canvas.FillCircle(x, y, 4.5f);
            }
            MarraztuPilula(canvas, $"{datua.OrduTestua} · {datua.OlatuTestua} m", x, area.Top - 22, HautapenKolorea, Colors.White);
        }
    }

    /// <summary>
    /// Goiko eskuineko legenda marrazten du (kolore bakoitzak zer adierazten duen).
    /// </summary>
    /// <param name="canvas">Marrazteko oihala.</param>
    /// <param name="rect">GraphicsView-aren eremu osoa.</param>
    /// <param name="mareaDago">Marea-daturik dagoen (bere elementua erakusteko).</param>
    private static void MarraztuLegenda(ICanvas canvas, RectF rect, bool mareaDago)
    {
        canvas.FontSize = 11;
        canvas.FontColor = TestuKolorea;
        float x = rect.Left + 52, y = rect.Top + 2;

        // Olatua: karratu degradatua
        canvas.FillColor = OlatuKolorea.WithAlpha(0.45f);
        canvas.FillRoundedRectangle(x, y + 1, 14, 10, 3);
        canvas.DrawString("Olatua", x + 20, y, 60, 12, HorizontalAlignment.Left, VerticalAlignment.Center);

        // Olatu luzea: lerro jarraitua
        x += 84;
        canvas.StrokeColor = OlatuLuzeKolorea;
        canvas.StrokeSize = 2;
        canvas.DrawLine(x, y + 6, x + 16, y + 6);
        canvas.DrawString("Olatu luzea", x + 22, y, 60, 12, HorizontalAlignment.Left, VerticalAlignment.Center);

        // Marea: lerro etena
        if (mareaDago)
        {
            x += 86;
            canvas.StrokeColor = MareaKolorea;
            canvas.StrokeDashPattern = new float[] { 6, 4 };
            canvas.DrawLine(x, y + 6, x + 16, y + 6);
            canvas.StrokeDashPattern = null;
            canvas.DrawString("Marea ▲▼", x + 22, y, 90, 12, HorizontalAlignment.Left, VerticalAlignment.Center);
        }
    }
}
