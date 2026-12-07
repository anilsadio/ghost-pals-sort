# Ghost Pal Sort: Engeller, Animasyonlar ve Boosterlar (Developer Dokümanı)

Taslak, 2026-12-07. Bu doküman oyundaki engellerin kurallarını, olması gereken animasyonları, booster sistemini ve engel tanıtım ekranını anlatır. Her bölümün sonunda **Kodda değişecek** kısmı, bugünkü koddan farkı gösterir.

Genel kurallar (değişmiyor):
- **Logic anında çalışır, görsel arkadan yetişir.** Dokunuş modeli hemen değiştirir ve event yollar; animasyonlar input'u bloklamaz (popup'lar ve Extra tube refit hariç).
- **Fast-forward:** yeni bir komut gelince çalışan tüm Pal tween'leri hızlanır. Bu dokümandaki yeni animasyonların hepsi (reveal, giver dolma, kapak, curtain) bu kurala uymalı: hızlanabilmeli ve yarıda kesilirse son haline atlayabilmeli.
- Her yeni animasyona bir SFX ve gerekiyorsa haptic eklenmeli.

---

## 1. Hidden (Mystery Pal)

**Kural**
- Hidden Pal gri, soru işaretli görünür; rengi oyuncuya gösterilmez.
- Bir hidden Pal tüpün en üstüne çıktığında (üstündeki Pal'lar alınınca) açılır ve rengi görünür.
- Açılan Pal'ın hemen altında **aynı renkte** hidden Pal'lar varsa onlar da aynı anda açılır (aynı renk dizisi birlikte açılır).
- Hidden Pal seçilemez, taşınamaz; önce açılması gerekir.
- Açılan bir Pal, Undo ile geri alınsa bile açık kalır.

**Animasyon**
- Açılma anında bir **particle efekti** oynar ve Pal gri hidden görünümünden normal renkli Pal'a geçer.
- Anıl'ın diğer oyunlarında kullandığı hidden açılma animasyonu burada kullanılabilir.
- Pal o sırada havadaysa (başka Pal'ın inişi bitmemişse) açılma, son inişten sonra oynar (bugünkü davranış).

**Kodda değişecek:** sadece görsel. `PalRevealedMessage` zaten var; BoardView'da particle + geçiş eklenecek.

---

## 2. Giver (duvardaki pencere)

**Kural**
- Giver, duvarda bir penceredir; raf üzerinde durmaz. Tahtada istenen yere konabilir (üstte, yan duvarda, satır arasındaki boşlukta, altta).
- Giver'ın görünen bölümü 1–4 Pal boyunda olabilir (level verisinde `GiverVisibleSlots`).
- **Giver'a Pal konamaz.** Ne üst üste koyma ne de boş yere bırakma: giver sadece içindeki Pal'ları **almak** için kullanılır.
- Görünen Pal'ların **hepsi** alınınca, sıradaki Pal'lar **toplu olarak** gelir (görünen slot sayısı kadar). Teker teker gelmez.
- Sıradaki Pal'ların rengi önceden görünmez.
- Giver'ın üstündeki **rakam, henüz gelmemiş Pal sayısını** gösterir. Ekranda görünen Pal'lar bu sayıya dahil değildir.
- Sıra bitip son Pal'lar da alındığında giver kapanır.
- Giver dolması geri alınamaz; Undo geçmişi temizlenir (bugünkü davranış).

**Animasyon**
- **Yeni Pal'ların gelişi:** Pal'lar pencerenin içinden çıkıyormuş gibi görünmeli. Bunun için 0'dan tam boyuta **scale up** animasyonu kullanılabilir (hafif overshoot ile). Toplu gelişte Pal'lar arasında küçük bir gecikme olabilir.
- **Rakam:** her dolmada yeni değere güncellenir (küçük bir punch/scale efekti).
- **Kapanış:** son Pal alındıktan sonra giver **kararır** (dimmed görünüm) ve rakamın olduğu yere bir **checkmark** gelir.

**Kodda değişecek**
- `GiverQueue.FreeSlots` bugün `VisibleSlots - Count` döndürüyor, yani giver'ın üstüne aynı renk Pal bırakılabiliyor. Bu **0** olmalı (veya giver'ın Access kuralı `CanReceive = false` vermeli). Solver da bu kuralla çalışacağı için giver'lı levellar yeniden doğrulanmalı.
- Giver görseli şu an kısa bir tüp + sayaç. Pencere sanatı ile değişecek.
- `GiverRefilledMessage` / `GiverClosedMessage` zaten var; animasyonlar bunlara bağlanır.

---

## 3. Tüp tamamlanma: kapak animasyonu

**Kural (değişmiyor)**
- Bir tüp aynı renkte tam dolunca kilitlenir (lock). Kilitli tüpten Pal alınamaz, tüpe Pal konamaz.
- Son renk de kilitlenince level kazanılır.

**Animasyon sırası**
1. Son Pal tüpe indikten sonra **kapak belirir** ve tüpün üstüne gelip **kapatır**.
2. Kapak oturduktan sonra tüp ve içindeki Pal'lar birlikte hafif bir **squash & stretch** (yukarı-aşağı esneme) yapar.
3. Ardından içindeki Pal'lar **kararır**, uyku moduna geçer gibi (uyku animasyonu + dimmed materyal).
- Son tüpün bu animasyonu bitince `WinPresentationDoneMessage` gider ve Level Complete popup'ı açılır (bugünkü akış).

**Kodda değişecek:** sadece görsel. `TubeLockedMessage` zaten var. Pal'ların dimmed materyalleri mevcut (`Pal_*_Dimmed`).

---

## 4. Colored tube (renkli tüp)

**Kural — kritik değişiklik**
- Renkli tüpün bir rengi vardır (`BoundColor`).
- **Bu tüpe sadece o renkteki Pal'lar konabilir.** Tamamlama dışında, Pal'ları geçici olarak taşımak için bile başka renk Pal bu tüpe eklenemez.
- Tüp boşken de sadece kendi rengini kabul eder.
- Tüpün içinde başlangıçta başka renk Pal'lar olabilir; bunlar **alınabilir**, ama üstlerine sadece tüpün rengi konabilir (o renk zaten üstteyse).
- Tüp sadece kendi rengiyle dolunca kilitlenir (bugünkü kural).

**Animasyon:** ek animasyon yok. Yanlış renk denendiğinde seçili grup zaten yerine iner; ek geri bildirim gerekmez.

**Kodda değişecek**
- Bugün `BoundColorLock` sadece kilitlenmeyi kontrol ediyor; tüp her rengi kabul ediyor. `MoveRules.IsValidTarget` içinde (veya tüp kuralına `Accepts(color)` eklenerek) renkli tüp için `color == BoundColor` şartı eklenmeli. Bu, boş tüp durumunu da kapsamalı.
- `MoveFinder` (hamle var mı kontrolü) ve Solver aynı kuralı kullandığı için fail tespiti ve level doğrulama otomatik uyar.
- **Renkli tüplü levellar bu kurala göre yeniden tasarlanacak** (53–58, 79, 90, 93, 94, 98, 99, 100). Kural kodlandıktan sonra generator ile tekrar üretilecek.

---

## 5. Curtain (perde / kapalı tüp)

**Kural**
- Perdeli tüp kapalıdır: içindekiler görünmez, Pal alınamaz, Pal konamaz.
- Perdenin bir rengi vardır (`CoverColor`). O renkteki tüp tamamlanıp kilitlendiğinde perde açılır.
- Perde açılınca tüpün en üstteki Pal'ı görünür (hidden ise açılır).
- Perde açılması geri alınamaz; Undo geçmişi temizlenir (bugünkü davranış).

**Animasyon**
- Perde açılırken **yukarı doğru çekiliyormuş gibi** kaybolmalı (perde yukarı toplanır/kayar, sonra görünmez olur). Sadece fade-out veya küçülme olmamalı; buna dikkat edilmeli.

**Kodda değişecek:** sadece görsel. Perde şu an placeholder blok; gerçek perde sanatı + yukarı çekilme animasyonu. `CoverOpenedMessage` zaten var.

---

## 6. Extra tube (raf sistemi ile)

**Kural (değişmiyor)**
- Level başına bir kez kullanılabilir. Kapasitesi hedef tüplerle aynıdır.
- Kilitlenmez; sadece Pal park etmek için kullanılır.

**Yeni yerleşim kuralı**
- Extra tube, level verisindeki extra-tube noktasına değil, **bir rafın sonuna** eklenir (varsayılan: alt sıranın rafının sağ ucu).
- Eklendiğinde **bütün tahta küçülür**, ama hiçbir tüp rafından ayrılmaz veya başka yere taşınmaz.
- Küçülme, tüpün ekleneceği **sıranın sol alt köşesi** sabit tutularak yapılır.

**Raf sisteminde nasıl yapılabilir (öneri)**
1. Yeni tüpün yeri: eklenecek sıranın son tüpünün x'i + tüp aralığı (`Spacing`), aynı y.
2. O sıranın son rafının genişliği bir tüp aralığı kadar uzatılır (raflar sliced sprite, `ShelfWidthScale` ile genişler). Sıra birden fazla raf parçasından oluşuyorsa sağdaki raf uzatılır.
3. Yeni board bounds ile `BoardLayout.FitBoard` yeni ölçeği hesaplar.
4. `BoardFitter.Refit` bugün root'u merkez etrafında ölçekliyor. Burada pivot olarak o sıranın sol alt köşesi kullanılmalı: ölçek değişirken `root.position`, bu nokta ekranda sabit kalacak şekilde birlikte animasyonlanır (`yeniPos = pivotDünya - (pivotLokal * yeniÖlçek)`). Tüpler ve raflar aynı root'un çocuğu olduğu için hepsi rafların üstünde kalır.
5. Küçülme bitince yeni tüp ve uzayan raf parçası scale-up ile belirir.
6. Küçülme sonunda tahta ekrandan taşıyorsa (sağ kenar) son bir kaydırma ile güvenli alana alınır.
- Sıra zaten 6 tüp ise (satır başına en fazla 6), tüp daha az tüplü bir sıraya eklenir; o da yoksa alt sıranın altına kısa yeni bir raf açılır.

**Kodda değişecek:** `LevelBuilder.CreateExtraTube` konumu raftan hesaplamalı, `BoardModel` / `IBoardReader` raf genişliği değişimini vermeli, `BoardFitter.Refit` pivotlu ölçekleme yapmalı. Input bloklama süresi (≤0.4 s) aynı kalır.

---

## 7. Boosterlar

**Kural**
- İlk 4 levelda boosterlar **kapalı**. 5. level ile açılır (bugünkü `BoosterUnlockLevel = 5`).
- Boosterlar artık **sayılı**. Oyuncu 5. levelda **5 Undo + 5 Extra Tube** ile başlar.
- Her **Very Hard** level ile oyuncuya **+3 Undo, +3 Extra Tube** eklenir (Very Hard levellar: 30, 37, 45, 52, 60, 67, 75, 82, 90, 100).
- Her Undo adımı 1 Undo harcar. Extra Tube kullanımı 1 Extra Tube harcar (level başına yine en fazla 1).
- Sayılar levellar arasında kaydedilir (`ISaveService`). Restart sayıları geri vermez.
- HUD'daki buton üstünde kalan sayı görünür.

**Kodda değişecek:** bugün Undo sınırsız, Extra Tube level başına 1 ve sayaç yok. `BoosterState` envanter tutmalı, save'e yazılmalı, `BoosterStateChangedMessage` sayıları taşımalı.

**Açık sorular**
- +3 / +3, Very Hard level **başlarken** mi verilir, **kazanınca** mı? (Öneri: başlarken, zor levelda yardım olsun.)
- Sayı 0 olunca ne olur? (Buton pasif mi, reklam/mağaza mı?)
- Aynı Very Hard'a restart ile tekrar girince tekrar verilmemeli (verildiği level index'i kaydedilmeli).

---

## 8. Engel tanıtım ekranı (New Item Unlocked)

Bir engel oyunda ilk kez geldiğinde, level başlarken bir tanıtım popup'ı açılır.

**Ne zaman açılır**
- Hidden: level 9, Curtain: level 19, Giver: level 31, Colored tube: level 53.
- Her engel için sadece bir kez gösterilir (gösterildiği save'e yazılır). Restart'ta tekrar açılmaz.
- Popup açıkken input bloklanır (popup kuralı); kapanınca level oynanır.

**Ekran düzeni** (referans görsel aşağıda)
1. **Üstte başlık:** "New Item" büyük yazı, altında "Unlocked!".
2. **Ortada engel görseli:** arkasında dönen ışık hüzmeleri (flare) ve parıltı particle'ları. Görsel hafif bir scale-up ile gelir.
3. **Altta açıklama kutusu:** engelin kısa açıklaması.
4. **Kapatma:** sağ üstte X butonu (ekrana dokunarak kapatma da olabilir).
- Arka plan: oyun ekranı karartılmış halde görünür.

**Unity'den ayarlanabilir olmalı**
- Her engel için bir kayıt (ör. `ObstacleIntroCatalog` ScriptableObject içinde liste):
  - Engel türü (Hidden / Curtain / Giver / Colored tube)
  - Gösterileceği level numarası
  - Engel görseli (sprite)
  - Başlık metni (varsayılan "New Item" / "Unlocked!")
  - Açıklama metni (boş bırakılabilir; metinler sonra eklenecek)
- Metinler kod değişmeden Inspector'dan değiştirilebilmeli.

**Referans**

![New Item Unlocked referansı](images/new_item_unlocked_reference.webp)
