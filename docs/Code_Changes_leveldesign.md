# leveldesign dalında yapılan kod değişiklikleri

Hazırlanma: 2026-12-07. Bu liste `leveldesign` dalında olup `development` dalında olmayan **kod** değişikliklerini anlatır. Level dosyaları, level üretme aracı (`LevelFlowGenerator.cs`) ve level akış dokümanı (`LevelFlow_100.md`) gibi level design işleri bu listede yok.

Developer bu değişiklikleri kendisi yapacak. Bu yüzden bunlar daha sonra geri alınacak. Her maddenin sonunda commit numarası ve geri alma notu var.

---

## 1. Tahta ölçeği ve ortalama

**Commit `012bba1`: Küçük tahtalar daha büyük, tüpler ortada**
- Tahtanın en fazla ne kadar büyüyebileceği koddaki sabit bir değerdi (`BoardLayout.k_MaxBoardScale = 1.25`). Bu değer `BoardLayoutConfig` içine `MaxBoardScale` ayarı olarak taşındı; Inspector'dan değiştirilebiliyor.
- Değer 1.25'ten 1.6'ya çıkarıldı (sonra 1.35'e indi, bkz. `8663349`). Az tüplü levellar ekranı daha çok dolduruyor.
- `BoardLayout.FitBoard` değişti:
  - Eskiden tüpler + üstteki "seçilen Pal'ın kalkma payı" birlikte ortalanıyordu. Bu yüzden küçük tahtalar ekranda aşağıda duruyordu.
  - Şimdi sadece tüpler ortalanıyor. Kalkma payı ölçek hesabında hâlâ sayılıyor ve üst HUD alanına taşmaması kontrol ediliyor.
  - Yeni parametreler: `maxScale`, `topHeadroom`.
- `BoardFitter` ve level editöründeki telefon önizlemesi (`RuntimeFrame.cs`) aynı yeni hesabı kullanıyor.
- Testler: `BoardLayoutTests.cs` yeni davranışa göre güncellendi.

**Commit `8663349`: Daha ince tüpler, her levelda aynı tüp boyu**
- Tüp genişliği 0.9'dan 0.612'ye indi (`BoardLayoutConfig.TubeWidth`, `TubeView.prefab`, `LevelEditorState.cs`).
- `MaxBoardScale` 1.35 oldu. Bu, bir sırada 6 tüpün iPhone genişliğine tam sığdığı ölçek. Az tüplü levellar da bu boyda kalıyor, böylece tüp her levelda aynı büyüklükte görünüyor.

**Commit `16bd3d9`: Level başına tüp boyu (`TubeScale`)**
- `LevelDefinition` içine `m_TubeScale` eklendi (0.5–1 arası, varsayılan 1). Kalabalık sıralı levellarda tüpler biraz küçültülebiliyor.
- Değer `LevelData.TubeScale` → `BoardModel.TubeScale` → `IBoardReader.TubeScale` ile görsele taşınıyor. Oyun kuralları bunu okumuyor.
- `BoardFitter`, en büyük ölçeği `MaxBoardScale × TubeScale` olarak kullanıyor.
- Tüpler küçülünce raflar ekranda aynı boyda kalsın diye raf genişliği aynı oranda büyütülüyor (`BoardView.ShelfWidthRatio`).
- Pal ölçeği 1'den 0.96'ya indi (`BoardLayoutConfig.asset`).

> **Geri alma:** `012bba1` ve `8663349` tek başına geri alınabilir, ama levellar 1.35 ölçeğe göre yerleştirildi. `TubeScale` geri alınırsa bunu 1'den farklı kullanan 4 levelın (0.78 ve 0.95) tüpleri büyür, sıralar ekrana sığmayabilir.

---

## 2. Raflar: genişlik ve 9-slice

**Commit `16bd3d9`**
- Her rafın kendi genişliği olabiliyor:
  - `LevelDefinition` içine `m_ShelfWidths` listesi eklendi (raflarla aynı sırada; boş veya 0 = standart raf).
  - `ShelfData` içine `WidthScale` alanı eklendi.
  - `BoardModel.GetShelfWidthScale(index)` ve `IBoardReader.GetShelfWidthScale(index)` eklendi.
- Raf sprite'ı 9-slice çiziliyor (`ShelfView.Place`): raf uzayınca sadece orta kısmı uzuyor, yuvarlak uçları ve yüksekliği aynı kalıyor.
- Raf oranı yeni sanata göre 125/265 oldu (`BoardLayout.k_ShelfAspect`); standart raf genişliği oranı 394/251 (`BoardLayoutConfig.k_DefaultShelfWidthRatio`).
- `BoardLayout.ShelfBounds` ve `BoardBounds` raf genişliğini hesaba katıyor; tahta sığdırma doğru çalışıyor.
- Level editörü (`LevelEditorState`, `LevelEdits`, `LevelCanvasDrawer`, `RuntimeFrame`): raf genişliğini ve `TubeScale`'i okuyor ve çiziyor; raf silinince genişlik listesi de güncelleniyor.
- Testler: `BoardLayoutTests.cs` (geniş raf sınırları).

> **Geri alma:** levellar 4–100 geniş raflar kullanıyor. Bu geri alınırsa bütün raflar standart genişlikte çizilir ve görüntü bozulur. Developer kendi versiyonunu yapmadan geri alınmamalı.

---

## 3. Uzun tüp (11'lik tüp) kuralları

**Commit `16bd3d9`**
- `LevelBuilder`: level kurulurken her rengin toplam Pal sayısı sayılıyor (tüplerdeki + giver sırasındakiler). `BoardModel.GetColorTotal(color)` ile okunuyor.
- `AnyColorLock`: bir tüp, ancak o rengin **bütün** Pal'larını içerdiğinde kilitleniyor. Böylece:
  - 11'lik uzun tüp, 11 Pal'ı olan renkle dolunca kilitleniyor.
  - O renkten 4 Pal ile dolan normal bir tüp erkenden kilitlenmiyor.
- `LevelValidator`:
  - Hedef tüp kapasitesi en fazla 12 olabiliyor (eskiden 10).
  - Level kapasitesinden farklı kapasitede bir hedef tüp, ancak toplamı o kapasiteye eşit bir renk varsa geçerli (`CheckTallTargets`).
  - Bir rengin toplamı 4 değilse, o toplama eşit kapasitede uzun tüp varsa hata verilmiyor (`HasTallTarget`).
- Testler: `TubeRuleTests.cs` (uzun tüp kilidi), `LevelValidatorTests.cs`, `SolverTests.cs`.

> **Geri alma:** uzun tüplü levellar (6, 11, 12, 13, 15, 26, 28, 35, 37, 45, 49, 54, 62, 66, 68, 74, 75, 77, 82, 86, 87, 90, 97, 100) bu kurallar olmadan doğrulamadan geçmez ve oynanamaz. Developer kendi versiyonunu yapmadan geri alınmamalı.

---

## 4. Pal hareketi ve idle animasyonu

**Commit `16bd3d9`**
- Pal'lar tüpler arasında **yay çizerek** gidiyor (`PalMotion.SetRoute`, `PalMotionDirector`):
  - Önce kaynak tüpten düz yukarı çıkıyor.
  - Sonra bir eğri (quadratic Bezier) ile hedef tüpün üstüne geliyor.
  - Sonra düz aşağı hedef tüpe iniyor.
  - Yayın yüksekliği, iki tüp arasındaki yatay mesafenin en fazla %40'ı (`k_ArcHeightPerDistance = 0.4`). Yan tüpe atlayış alçak kalıyor.
- Idle animasyonu her turdan sonra bekliyor (`PalView`):
  - Pal idle animasyonunu bir kez oynatıyor, ilk karede durup 3–5 saniye bekliyor, sonra tekrar oynatıyor.
  - Süreler `GameFeelConfig` içinde: `IdlePauseMin = 3`, `IdlePauseMax = 5`. İkisi 0 yapılırsa beklemeden döngü oynar.

> **Geri alma:** levellardan bağımsız, istenildiği zaman geri alınabilir.

---

## 5. Seçim efekti

**Commit `0115d05`**
- Outline çok kalın görünüyordu, çünkü hayalet modelinin import ölçeği büyük ve outline nesne uzayında genişletiliyordu. Artık dünya uzayında genişletiliyor; kalınlık 0.05 (`Outline.shader`, `Outline.mat`).
- Seçim parıltısı eskiden grubun ortasında tek bir particle sistemiydi. Artık seçilen **her Pal'da ayrı** bir parıltı oynuyor; kopyalar gerektiğinde oluşturuluyor ve tekrar kullanılıyor (`SelectionFxView.cs`).
- `TDD.md` içinde ilgili satır güncellendi.

> **Geri alma:** levellardan bağımsız, istenildiği zaman geri alınabilir.

---

## 6. Art

**Commit `16bd3d9`**
- Tüp sanatı Tubev2 ile değiştirildi (`Assets/Art/Tubes/Tube.png`): yeni 9-slice sınırları, PPU ve Pal yerleşim ofseti. `TubeView.prefab` buna göre ayarlandı.
- Raf sanatı Shelfv4 ile değiştirildi (`Assets/Art/Board/Shelf.png`), atlas yeniden paketlendi.
- Bazı materyallerin renk değerleri güncellendi: `Cover_Black/Green/Purple/White/Yellow`, `Pal_Black_Dimmed`, `Pal_Eyes`, `Tube_Color_Purple/Teal/Yellow`.

**Commit `2506072`**
- `Cover_Orange/Pink/Teal` ve `Tube_Color_Blue/Orange/Pink/White` materyallerinde `_Color` değeri `_BaseColor` ile eşitlendi (Unity'nin yeniden kaydetmesi, görsel fark yok).

> **Geri alma:** raf sanatı geri alınırsa 9-slice ayarları ve raf oranı (madde 2) uyumsuz olur; ikisi birlikte ele alınmalı.

---

## 7. 11. renk: Brown

**Commit `2506072`**
- `PalColor` enum'una `Brown = 11` eklendi (enum'un sonuna; kayıtlı enumlar sadece sona ekleme ile büyür).
- Yeni materyaller (Orange'dan kopyalanıp renk değiştirildi):
  - `Pal_Brown.mat` (0.55, 0.33, 0.17)
  - `Pal_Brown_Dimmed.mat`
  - `Tube_Color_Brown.mat` (alfa 0.6)
  - `Cover_Brown.mat`
- `PalCatalog.asset`: Brown için kayıt eklendi (mesh ve sembol Orange'dan kopya, görüntü rengi kahverengi). **Brown için ayrı Pal sanatı ve sembolü henüz yok.**
- Level editörü: renk fırçası sayısı 10'dan 11'e çıktı (`BrushPanel.cs`, `SelectionPanel.cs`, `k_ColorCount = 11`).
- Level yazı formatında Brown'ın harfi `N` (`LevelSpecParser.cs`, test tarafında `LevelDataFactory.cs`); test `LevelDataFactoryTests.cs` 11 rengi kontrol ediyor.

> **Geri alma:** 11 renkli levellar (43, 60, 67, 79, 80, 81, 82, 89, 100) Brown kullanıyor. Brown geri alınırsa bu levellar açılmaz. Developer kendi versiyonunu yapmadan geri alınmamalı.

---

## Özet: geri alma sırası

| Değişiklik | Commit | Levellar bağlı mı? |
|---|---|---|
| Tahta ölçeği ve ortalama | `012bba1`, `8663349` | Hayır (levellar 1.35 ölçeğe göre yerleşti) |
| Level başına tüp boyu (`TubeScale`) | `16bd3d9` | Kısmen |
| Raf genişliği ve 9-slice | `16bd3d9` | **Evet**, levellar 4–100 |
| Uzun tüp kuralları | `16bd3d9` | **Evet**, uzun tüplü levellar |
| Pal hareketi (yay) ve idle bekleme | `16bd3d9` | Hayır |
| Seçim efekti | `0115d05` | Hayır |
| Tüp ve raf sanatı | `16bd3d9` | Raf sanatı madde 2 ile birlikte |
| Brown rengi | `2506072` | **Evet**, 11 renkli levellar |

Levellara bağlı olanlar (raf genişliği, uzun tüp, Brown, `TubeScale`), developer kendi versiyonunu `development` dalına ekledikten sonra geri alınmalı. Diğerleri istenildiği zaman geri alınabilir.
