using System;

namespace Modelist
{
    /// <summary>
    /// Tarayıcının okunan son adresi. Adres ancak okunduğu pencere ve sayfa için geçerlidir: yeni açılan Chrome'a ya da
    /// yeni sekmeye önceki sitenin adı yakıştırılmaz.
    /// </summary>
    internal sealed class AdresHafizasi
    {
        long pencere;
        string baslik, site = "";
        DateTime okuma;             // son okumanın başladığı an
        DateTime? bekleyis;         // henüz okunmamış sayfanın ilk görüldüğü an

        /// <param name="yeniSite">Okunan alan adı; adres çubuğu okunamadıysa (yeni sekme, adres yazılırken) null</param>
        /// <param name="basladi">Okumanın başladığı an</param>
        public void Yaz(long h, string b, string yeniSite, DateTime basladi)
        {
            if (yeniSite != null) site = yeniSite;
            else if (h != pencere || b != baslik) site = "";     // aynı sayfada adres yazılıyorsa eski bilgi durur
            pencere = h;
            baslik = b;
            okuma = basladi;
        }

        /// <param name="bekleniyor">Bu sayfa henüz okunmadı</param>
        public string Al(long h, string b, DateTime simdi, out bool bekleniyor)
        {
            bekleniyor = false;
            if (h == pencere && b == baslik) { bekleyis = null; return site; }
            if (bekleyis == null) bekleyis = simdi;
            // Başlığı durmadan değişen sayfa ("(1) yeni mesaj"): sayfa açıldıktan sonra okunmuş adres geçerlidir.
            else if (h == pencere && okuma >= bekleyis.Value) return site;
            bekleniyor = true;
            return "";
        }
    }
}
