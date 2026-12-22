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

        /// <param name="yeniSite">Okunan alan adı; adres çubuğu okunamadıysa (yeni sekme, adres yazılırken) null</param>
        public void Yaz(long h, string b, string yeniSite)
        {
            if (yeniSite != null) site = yeniSite;
            else if (h != pencere || b != baslik) site = "";     // aynı sayfada adres yazılıyorsa eski bilgi durur
            pencere = h;
            baslik = b;
        }

        /// <param name="bekleniyor">Bu sayfa henüz okunmadı</param>
        public string Al(long h, string b, out bool bekleniyor)
        {
            bekleniyor = h != pencere || b != baslik;
            return bekleniyor ? "" : site;
        }
    }
}
