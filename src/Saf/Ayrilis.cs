using System;
using System.Collections.Generic;
using System.Linq;

namespace Modelist
{
    /// <summary>Gözün bir bakışta gördüğü.</summary>
    internal struct Bakis
    {
        public DateTime An;
        public int Saniye;
        /// <summary>Öndeki yer; masa kilitliyse, belli değilse ya da önde Modelist varsa null.</summary>
        public Yer Yer;
        /// <summary>Ne kadardır dokunulmadı.</summary>
        public TimeSpan Durgun;
        public bool Mesai;

        /// <summary>Kalıp çiziliyor: çizim penceresi önde, bırakılalı da iki dakika olmadı.</summary>
        public bool Kalip { get { return Yer != null && Yer.Tur == Tur.Kalip && Durgun < Sayac.AraSiniri; } }
    }

    /// <summary>
    /// Kalıptan kısa ayrılış. Çizerken nota, ölçüye bakmak için Gerber aşağı alınır; bir dakika dolmadan dönülürse aradaki
    /// süre de çizimdir. Dönülüp dönülmeyeceği belli olana kadar o süre hiçbir yere yazılmaz. Dönülmezse ya da oyalanmaya
    /// geçilirse kalıba girmez, nerede geçtiyse oraya yazılır.
    /// </summary>
    internal sealed class Ayrilis
    {
        public static readonly TimeSpan Sinir = TimeSpan.FromMinutes(1);

        readonly List<Bakis> bekleyen = new List<Bakis>();
        DateTime? son;          // kalıpta görülen son an; çizim bırakıldıysa null

        /// <summary>Kalıpta: çiziyor ya da ayrılalı bir dakika olmadı.</summary>
        public bool Kalipta { get { return son != null; } }

        /// <summary>Kalıba yazılıp yazılmayacağı daha belli olmayan saniyeler.</summary>
        public int Bekleyen { get { return bekleyen.Sum(x => x.Saniye); } }

        /// <summary>Yeni bakışı alır, yeri belli olanları sırasıyla verir; ayrılış sürerken boş döner.</summary>
        public List<Bakis> Bak(Bakis b)
        {
            var l = new List<Bakis>();
            bool yakin = son != null && b.An >= son.Value && b.An - son.Value <= Sinir;
            bool birakti = b.Durgun >= Sayac.AraSiniri || (b.Yer != null && Tur.Oyalandi(b.Yer.Tur));
            if (yakin && !b.Kalip && !birakti) { bekleyen.Add(b); return l; }
            foreach (Bakis x in bekleyen)
            {
                Bakis y = x;
                if (yakin && b.Kalip) { y.Yer = b.Yer; y.Durgun = TimeSpan.Zero; }
                l.Add(y);
            }
            bekleyen.Clear();
            son = b.Kalip ? b.An : (DateTime?)null;
            l.Add(b);
            return l;
        }

        public void Unut() { bekleyen.Clear(); son = null; }
    }
}
