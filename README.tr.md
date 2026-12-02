<div align="center">

# TileMatch

[English](README.md) | **Türkçe**

Unity ile yapılmış, mobil uyumlu bir üçlü taş eşleştirme bulmaca oyunu.<br>
Katmanlı tahtadaki taşları seç, 7 slotluk tepsiyi doldur, aynı üç taşı eşleştir ve tahtayı temizle.

### [▶ Hemen Oyna](https://enes0102.github.io/tilematch/)

</div>

## Hakkında

Tepsi dolmadan bütün taşları temizle. Üstü başka taşlarla kapalı taşlar kilitlidir, bu yüzden önce hangisini açacağını planlaman gerekir. Aynı üç taşı eşleştirince tepsiden silinir, art arda eşleştirmeler komboyu büyütür ve her seviyede en fazla üç yıldız kazanabilirsin.

> Telefon dahil her modern tarayıcıda çalışır. FPS sayacını görmek için adresin sonuna `?fps` ekle.

## Neden Yaptım

TileMatch'i Unity'i ve mobil oyun geliştirmeyi öğrenmek için yaptım: katmanlı tahta mantığı, kapalı taşları algılama, tepsi ve eşleştirme sistemi, her zaman çözülebilir kalan seviye üretimi ve menüden kazanma ve kaybetme ekranlarına kadar eksiksiz bir oyun döngüsü.

Bu projenin geliştirilmesinde yapay zeka desteği alınmıştır.

## Nasıl Oynanır

| Eylem | Sonuç |
| --- | --- |
| Serbest bir taşa dokun / tıkla | Taş tepsiye gider |
| Aynı 3 taşı eşleştir | Tepsiden silinirler |
| Tepsi dolar (7 taş) | Kaybedersin |
| Bütün tahtayı temizle | Kazanırsın |

## Özellikler

- **Katmanlı tahta**: üstündeki taşlar kalkınca açılan kapalı taşlar
- **7 slotlu tepsi** ve 3'lü eşleştirme
- **Kazanma / kaybetme ekranları**, kombo ve puan sistemi, her seviyede en fazla 3 yıldız
- **Güçlendiriciler**: geri al, karıştır ve sihirli değnek
- **Her zaman çözülebilen seviyeler**, zamanla artan zorluk
- **Efektler ve ses**, tatmin edici bir oyun hissi için
- **Yerel kayıt**: açılan seviyeler ve yıldızlar kendi tarayıcında ya da cihazında saklanır
- **Mobil yerleşim**, ekran boyutuna göre uyum sağlar

## Yerelde Çalıştırma

Tarayıcıda oynamak için kurulum gerekmez: [enes0102.github.io/tilematch](https://enes0102.github.io/tilematch/).

Projeyi Unity'de açmak için:

- **Unity 6000.6.6f1** (Universal Render Pipeline) gerekir; farklı sürümle açma.
- Repoyu klonla: `git clone https://github.com/Enes0102/tilematch.git`
- Unity Hub → **Add project from disk** → klasörü seç.
- `Assets/_Project/Scenes/Game.unity` sahnesini aç ve **Play**'e bas.

## Proje Yapısı

```
tilematch/
├── Assets/
│   └── _Project/
│       ├── Art/         # Taş ve arayüz görselleri
│       ├── Audio/       # Ses efektleri
│       ├── Levels/      # Seviye verileri
│       ├── Scenes/      # Ana oyun sahnesi
│       ├── Scripts/     # Tahta, tepsi, oyun mantığı, seviye üretimi, arayüz ve efektler
│       └── Tests/       # Edit mode testleri
├── Packages/            # Unity paket listesi
├── ProjectSettings/     # Unity proje ayarları
├── README.md            # İngilizce dokümantasyon
└── README.tr.md         # Türkçe dokümantasyon
```

## Kullanılan Teknolojiler

- Unity 6 (Universal Render Pipeline)
- C#
- WebGL, GitHub Pages ile yayında

## Geliştirici

**Enescan Güleryüz** — [@Enes0102](https://github.com/Enes0102)
