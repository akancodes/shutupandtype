<p align="center"><img src="docs/icon.png" width="112" height="112" alt=""></p>

<h1 align="center">shutupandtype</h1>

<p align="center">
  <b>Windows ve macOS için ücretsiz, açık kaynak bir Wispr Flow alternatifi.</b><br>
  Tuşa bas, konuş, bırak. Söylediklerin imlecin olduğu yere düşer. Klavyen nihayet izin günü alır.
</p>

<p align="center">
  <a href="https://github.com/akancodes/shutupandtype/releases/latest"><b>İndir</b></a> ·
  Abonelik yok, kendi anahtarın: saatlik konuşma yaklaşık 0,27 $ ·
  Hesap yok, takip yok ·
  <a href="README.md">English</a> ·
  <a href="https://madeat3am.dev">madeat3am.dev</a>
</p>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/screenshot-dark.png">
  <img src="docs/screenshot-light.png" alt="shutupandtype penceresi: büyük mürekkep tuş, tuş başlıklarıyla 'Hold Mouse 4', yazım modları ve son dikteler">
</picture>

## Neden shutupandtype

Dakikada 150 kelime konuşuyorsun, 40 kelime yazıyorsun, aradaki farkı da otomatik düzeltmeyle kavga ederek
harcıyorsun. Dikte uygulamaları bunu aylık ücretle çözüyor; "bir mikrofon ve bir API çağrısı" için epey para.

shutupandtype aynısı, ücreti hariç. Bildirim alanında (Mac'te menü çubuğunda) durur, yalnızca kısayolu basılı
tuttuğun sürece dinler, kaydı **kendi OpenAI anahtarınla** bir konuşmadan yazıya modeline gönderir ve sonucu öndeki
pencereye yapıştırır: terminaldeki Claude Code, bir sohbet kutusu, bir e-posta, bir commit mesajı. `gpt-transcribe`
ile bir saatlik konuşma yaklaşık **0,27 $**. Paran bitmeden söyleyecek lafın biter.

## Kullanım

**Windows 10 / 11**

1. [Son sürümden](https://github.com/akancodes/shutupandtype/releases/latest) `shutupandtype-windows.exe`'yi indir ve
   çalıştır. Tek dosya, kurulum yok. İmzalı değil (sertifika bu uygulamanın kazandıracağından pahalı), SmartScreen
   sorarsa: **Ek bilgi → Yine de çalıştır**.
2. [OpenAI API anahtarını](https://platform.openai.com/api-keys) kopyala, **Paste key**'e tıkla. Denenir, sonra Windows
   kullanıcına özel şifrelenerek saklanır.
3. Bir metin alanına tıkla, **`Ctrl + Win`'i basılı tut**, konuş, bırak.

Kendini bu reponun sürümlerinden günceller: yalnızca sen konuşmuyorken ve yalnızca boyutu ve SHA-256'sı GitHub'ın
söylediğiyle tutan bir dosyayla.

**macOS 13 ve sonrası** (Apple silicon ve Intel)

1. [Son sürümden](https://github.com/akancodes/shutupandtype/releases/latest) `shutupandtype-mac.zip`'i indir, aç,
   **shutupandtype**'ı **Uygulamalar**'a sürükle.
2. Apple onaylı (notarized) olmadığı için ilk açılış bir kez reddedilir: **Sistem Ayarları → Gizlilik ve Güvenlik**'te
   aşağı kaydır, shutupandtype'ın yanındaki **Yine de Aç**'a tıkla.
3. Sorduğunda **Erişilebilirlik**'te shutupandtype'ı aç (kısayolu duyar, onunla yapıştırır) ve **mikrofona** izin ver.
   Sonra API anahtarını yapıştır; giriş anahtar zincirinde saklanır.
4. Bir metin alanına tıkla, **`Fn`'yi (🌐) basılı tut**, konuş, bırak. 🌐 tuşu emoji açıyor ya da klavye dilini
   değiştiriyorsa **Sistem Ayarları → Klavye → 🌐 tuşuna basınca → Hiçbir Şey Yapma** yap; pencere de söyler.

Güncellemeden sonra macOS imzasız uygulamanın Erişilebilirlik iznini unutur: shutupandtype'ı listeden **−** ile
kaldırıp yeniden aç.

**iPhone:** iPhone uygulamasının ve klavyesinin kodu `ios/` içinde ama henüz derlenip yayınlanmıyor. Sonra. Muhtemelen
gece 3'te.

| Ne yaparsan | Ne olur |
|---|---|
| `Ctrl + Win` (Mac: `Fn`) basılı | Basılı tuttukça dinler, bırakınca yapıştırır |
| Basılıyken `Space` | Eller serbest: konuşmaya devam et, kısayola tekrar basınca gönderir |
| `Esc` | Kaydı ya da yoldaki yazıyı iptal eder |
| Geri al kısayoluna dokun (Windows) | Son dikteyi geri siler: 10 dakika içinde ve yalnızca gittiği pencerede |
| Penceredeki son diktelerin yanında **Paste** | Onu shutupandtype'tan önce açık olan pencereye yapıştırır |
| Tepsi simgesine sol tık (Mac: menü çubuğu simgesinin menüsü) | Eller serbest dikteyi fareyle başlatır/bitirir |

**Canlı yazı** (Windows): konuşurken her duraklamada o ana kadarkini yazıya döker ve ekranın altındaki balonda gösterir;
bırakınca yalnızca son birkaç saniye beklenir. **Clean up** (varsayılan açık): eee, ıı, takılmalar, tekrarlar ve yarım
cümleler gider, "üçte, yok yok, dörtte" "dörtte" olur; kelimelerin kalır. Ana sayfadan kapatırsan duyulduğu gibi yazar.

**Ses araçları** (Windows; her biri için önce Ayarlar'da bir kısayol seç):

| Ne yaparsan | Ne olur |
|---|---|
| Çeviri kısayolunu basılı tutup herhangi bir dilde konuş | İngilizce yazılır |
| Metni seç, düzenleme kısayolunu basılı tut, "kısalt" / "daha resmi yap" de | Seçili metin düzenlenmiş haliyle değişir; seçim yoksa istediğini yazar |
| Tekrar yapıştır kısayoluna dokun | Son dikteyi bulunduğun yere tekrar yapıştırır |
| "Yeni satır" / "yeni paragraf" de | Kelimeler yerine satır atlar |
| Sonunda ayrı bir cümle olarak "gönder" de | Metinden sonra Enter'a basar: Claude Code'da prompt'u gönderir |
| Sadece "sil" de | Son dikteyi geri siler |

**Modlar** (Windows ve Mac): sözlerinin nasıl yazılacağı. Her mod kendi cümlelerinle yazdığın bir talimattır;
bir sohbet modeli onu konuşmana uygular, konuşmanı asla cevaplamaz. Dördü hazır gelir, düzenlenir, silinir, yenisi eklenir:
Prompt (Claude Code için düzgün bir prompt), List (madde listesi), Commit message, Email. Hiçbiri devrede değilken
Clean up açıksa sözlerin temizlenir, kapalıysa olduğu gibi yazılır.

Hangisinin kullanılacağı: modun kendi kısayolu önce gelir, sonra öndeki uygulama (Prompt; Windows Terminal, VS Code,
Cursor, Claude uygulaması, Terminal, iTerm2 gibi yerlerde kendiliğinden devrede), sonra aktif mod. Aktif modu pencerenin
ana sayfasından, tepsi/menü çubuğu menüsünden ya da sonraki mod kısayoluyla seçersin.

**Toplantı notları** (Windows 11): shutupandtype bir aramayı dinleyip yazıya döker. Discord hazır gelir; başka arama
uygulamaları Ayarlar'dan süreç adıyla eklenir (`Zoom`, `ms-teams`, `slack`).

| Ne yaparsan | Ne olur |
|---|---|
| Discord'da bir aramaya katıl | Bir bildirim not almayı önerir: tıkla. Tıklamadan hiçbir şey kaydedilmez |
| Ya da Meetings sekmesinden, tepsi menüsünden veya toplantı kısayolundan başlat | Açık arama uygulaması yoksa yalnızca mikrofon dinler: odadaki bir toplantı |
| Aramayı kapat ya da **Stop and write notes** | Birkaç saniye sonra notlar açılır: kısa özet, kararlar, kimin ne yapacağı, önemli noktalar, açık sorular; altında tüm döküm |

Windows, arama uygulamasının sesini diğer seslerden ayrı kaydeder (başka yerde çalan müzik ya da video karışmaz),
mikrofonu da ayrı: mikrofon sensin, uygulama karşı taraf; döküm kimin ne dediğini böyle bilir. Arama sürerken kimlerin
olduğunu yazarsan karşı taraf adıyla geçer. Sessizlik hiç gönderilmez; notları, toplantı hangi dildeyse o dilde bir
sohbet modeli (`gpt-6-luna`, bir saatlik toplantı için bir sentin altında) yazar. Her toplantı `Belgeler\shutupandtype meetings`
klasöründe (ya da seçtiğin, eşitlenen bir klasörde) bir Markdown dosyasıdır. Karşı tarafı da kaydettiğini, başlamadan söyle.

Türkçe ve İngilizceyi cümle içinde karıştırabilirsin; `language` boş kalsın. Ayarlar, gizlilik ve derleme için
[İngilizce README](README.md).

## Gece 3'te yapıldı

shutupandtype, [madeat3am.dev](https://madeat3am.dev)'deki küçük ve biraz kafayı yemiş araçlardan biri: kimsenin bir
şey yapmaması gereken saatlerde yapılmış şeyler. Yine de çalışıyor. Issue ve pull request'ler açık, tercihen gündüz.

## Lisans

MIT © 2026 Bayram Akan
