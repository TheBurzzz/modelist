using System;
using System.Collections.Generic;

namespace Modelist
{
    /// <summary>
    /// Bilgisayarın başında gerçekten biri var mı. Windows en küçük kıpırtıyı da dokunma sayar; masaya çarpınca ya da masa
    /// titreyince oynayan fare, moladaki süreyi iş gibi gösterirdi. Burada tıklamak yeter; tıklama yoksa yirmi saniyenin en
    /// az üçünde fare gözle görülür biçimde oynamış ya da klavyeye basılmış olmalıdır. Gerber'de ise fareyi oynatmak yetmez,
    /// tıklamak ya da yazmak gerekir (Tiklamasiz).
    /// </summary>
    internal sealed class Dokunus
    {
        const int Titreme = 6;                  // piksel: bir saniyede bundan az oynayan fare titriyordur
        const int Gereken = 3;
        static readonly TimeSpan Aralik = TimeSpan.FromSeconds(20), Saniye = TimeSpan.FromSeconds(1), TitremeSonrasi = TimeSpan.FromSeconds(5);

        // Dokunulan ve yazılan son saniyeler
        readonly Queue<DateTime> canli = new Queue<DateTime>(), yazili = new Queue<DateTime>();
        bool basladi, tusGibi;
        DateTime son, sonIs, saniye, titredi = DateTime.MinValue;
        uint giris;
        int x, y, x0, x1, y0, y1;

        /// <summary>Son tıklamadan ya da yazmadan beri geçen süre.</summary>
        public TimeSpan Tiklamasiz { get; private set; }

        /// <summary>Gerçekten dokunulmayalı geçen süre. Saniyede birkaç kez çağrılır.</summary>
        /// <param name="bosta">Windows'un gördüğü son girdiden beri geçen süre</param>
        /// <param name="girisNo">O girdinin zamanı (Windows'un sayacı); değiştiyse yeni girdi var</param>
        /// <param name="fx">Farenin yeri</param>
        /// <param name="tiklandi">Son bakıştan beri fare düğmesine basıldı</param>
        public TimeSpan Bak(DateTime simdi, TimeSpan bosta, uint girisNo, int fx, int fy, bool tiklandi)
        {
            DateTime an = simdi - bosta;
            if (!basladi || simdi < saniye)
            {
                basladi = true;
                son = sonIs = an;
                giris = girisNo;
                canli.Clear();
                yazili.Clear();
                YeniSaniye(simdi, fx, fy);
                return Tiklamasiz = bosta;
            }
            bool girdi = girisNo != giris, yerinde = fx == x && fy == y;
            giris = girisNo;
            if (!yerinde)
            {
                x0 = Math.Min(x0, fx); x1 = Math.Max(x1, fx);
                y0 = Math.Min(y0, fy); y1 = Math.Max(y1, fy);
                x = fx; y = fy;
            }
            else if (girdi) tusGibi = true;         // fare yerinde: klavye ya da tekerlek

            Eskit(canli, simdi);
            Eskit(yazili, simdi);
            if (tiklandi || (girdi && canli.Count >= Gereken)) son = an;
            if (tiklandi || (girdi && yerinde && yazili.Count >= Gereken)) sonIs = an;

            if (simdi - saniye >= Saniye)
            {
                int oynama = Math.Max(x1 - x0, y1 - y0);
                if (oynama > 0 && oynama < Titreme) titredi = simdi;
                bool yazdi = oynama == 0 && tusGibi && simdi - titredi > TitremeSonrasi;
                if (yazdi) yazili.Enqueue(simdi);
                if (yazdi || oynama >= Titreme) canli.Enqueue(simdi);
                if (yazdi && yazili.Count >= Gereken) sonIs = an;
                if ((yazdi || oynama >= Titreme) && canli.Count >= Gereken) son = an;
                YeniSaniye(simdi, fx, fy);
            }
            Tiklamasiz = simdi > sonIs ? simdi - sonIs : TimeSpan.Zero;
            return simdi > son ? simdi - son : TimeSpan.Zero;
        }

        /// <summary>Masada biri olduğu başka yoldan anlaşıldı (Alt+Tab tek tuştur, yazmak sayılmaz).</summary>
        public void Dokunuldu(DateTime simdi)
        {
            son = sonIs = simdi;
            Tiklamasiz = TimeSpan.Zero;
        }

        static void Eskit(Queue<DateTime> q, DateTime simdi) { while (q.Count > 0 && simdi - q.Peek() > Aralik) q.Dequeue(); }

        void YeniSaniye(DateTime simdi, int fx, int fy)
        {
            saniye = simdi;
            x = x0 = x1 = fx;
            y = y0 = y1 = fy;
            tusGibi = false;
        }
    }
}
