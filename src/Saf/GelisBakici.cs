using System;

namespace Modelist
{
    /// <summary>
    /// İşe geliş: bilgisayar kendiliğinden açılmış olabilir, o yüzden saate değil klavye ve fareye bakılır.
    /// Masaya çarpma gibi bir iki kıpırtı sayılmaz; kısa sürede on saniye dokunulmuş olması gerekir.
    /// </summary>
    internal sealed class GelisBakici
    {
        const int Gereken = 10;
        int canli;
        DateTime gun;

        /// <summary>Her saniye. Bugünkü geliş az önce yazıldıysa true.</summary>
        /// <param name="ilkGorulen">Gözün bugün gördüğü ilk an (program gün ortasında yeniden açıldıysa)</param>
        public bool Bak(Defter d, DateTime simdi, TimeSpan bosta, DateTime? ilkGorulen)
        {
            if (gun != simdi.Date) { gun = simdi.Date; canli = 0; }
            Gun g = d.Al(simdi);
            if (g != null && g.Gelis > 0) return false;
            if (bosta > TimeSpan.FromMinutes(2)) canli = 0;
            else if (bosta < TimeSpan.FromSeconds(1.5)) canli++;
            if (canli < Gereken) return false;
            DateTime an = ilkGorulen != null && ilkGorulen.Value.Date == simdi.Date && ilkGorulen.Value < simdi ? ilkGorulen.Value : simdi;
            d.AlYadaAc(simdi).Gelis = Math.Max(1, (int)an.TimeOfDay.TotalMinutes);
            return true;
        }

        /// <summary>Gün başında: gelişin tutulmaya başlandığı ve son bakılan gün.</summary>
        public static bool GunAc(Defter d, DateTime bugun)
        {
            if (d.SonGun == bugun) return false;
            if (d.GelisBasi == default(DateTime)) d.GelisBasi = bugun;
            d.SonGun = bugun;
            return true;
        }
    }
}
