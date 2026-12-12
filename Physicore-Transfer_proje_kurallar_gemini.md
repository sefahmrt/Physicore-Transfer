# Physicore-Transfer — Proje Kuralları ve Çalışma Rehberi (`GEMINI.md`)

Bu dosya, Antigravity / Gemini tabanlı yapay zeka asistanlarının `C:\Users\sefo\Physicore-Transfer` projesinde çalışırken uyması gereken **zorunlu** kuralları, token/kredi koruma kısıtlarını ve tasarım standartlarını tanımlar.

---

## 1. Tarama ve Bağlam Yönetimi (Kredi Koruma Kuralları)

- **Tam Proje Taraması Yasak:** Proje genelinde `find_by_name`, `list_dir`, `grep_search`, `codebase_search` veya `find_in_files` araçlarını **KESİNLİKLE ÇAĞIRMA**.
- **Göreve Göre Hafıza Dosyası Oku:**
  - **C# Script Yazımı / Hata Ayıklama Görevlerinde:** Yalnızca `C:\Users\sefo\Physicore-Transfer\Physicore-Transfer_project_memory.md` ve `C:\Users\sefo\Physicore-Transfer\Physicore-Transfer_Scripts.md` dosyalarını oku.
  - **Sahne Mimarisi ve Level Design Görevlerinde:** Yalnızca `C:\Users\sefo\Physicore-Transfer\Physicore-Transfer_project_memory.md` ve `C:\Users\sefo\Physicore-Transfer\level_design_principles.md` dosyalarını oku. **`Physicore-Transfer_Scripts.md` veya `.cs` kaynak kodlarını KESİNLİKLE okuma.**
- **Sahne Dosyalarını YAML Olarak Okuma:** `.unity` sahne dosyalarını kesinlikle düz metin/YAML olarak açıp okuma; sahneye yalnızca Unity MCP `open_scene` aracı üzerinden eriş.
- **Gereksiz Klasörleri Açma:** `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Obj/`, `Build/` klasörlerini ve kullanıcının açıkça belirtmediği sahne/script dosyalarını okuma.
- **Doğrudan Hedef Odaklı Çalış:** Sadece kullanıcının promptunda adı geçen sahne, prefab veya C# script dosyalarını aç ve düzenle.

---

## 2. Unity MCP ve Sahne Düzenleme Kuralları

- **Yalnızca Edit Mode:** Tüm Unity MCP sahne ve hiyerarşi işlemlerini **Edit Mode** (Scene View) üzerinde gerçekleştir. **Play Mode'a KESİNLİKLE girme** (Unity MCP üzerinde recursive `PlayerLoop` hatasına yol açar).
- **Roslyn (`execute_code`) ile Toplu İşlem:** Sahne incelemelerinde tüm bileşen/materyal dökümü yerine `execute_code` ile yalnızca ilgili objelerin `name`, `position` ve `scale` özetini al. Toplu mimari blok yerleşimi, hizalama ve 15 eksenli SAT OBB + coplanar Z-fighting kontrollerini tek seferde `execute_code` ile çalıştır.
- **Prefab Önceliği:** Yeni mekanikler ve bölüm elemanları oluştururken sıfırdan ilkel (primitive) obje dizmek yerine proje prefablarını kullan:
  - Temel Yapılar: `Assets/_Project/Prefabs/` (`Player.prefab`, `Base.prefab`, `Door.prefab`, `PressurePlate.prefab`, `Crate.prefab`, `Crate Area.prefab`, `Source Box.prefab`, `Source Area.prefab`, `SourcePad.prefab`, `CheckPoint.prefab`, `Goal Zone.prefab`, `LevelFlowCanvas.prefab`, `MainCanvas.prefab`, `ZoneTrigger.prefab`)
  - Seviye Elemanları: `Assets/_Project/Prefabs/LevelElements/` (`WaterBlock.prefab`, `FragileBarrier.prefab`, `ReceiverRamp.prefab`, `PitRespawnZone.prefab`)
- **Sahne Kaydı ve Doğrulama:** Her sahne değişikliğinden sonra `manage_scene(validate)` çalıştır, `TutorialPanelController` (`targetPressurePlate`, `targetManualTrigger`), `SlidingDoor` – `PressurePlate` bağlantıları ve `PitRespawnZone` konumlarının sağlam olduğunu ve Unity Console'da 0 hata bulunduğunu doğrula, ardından sahneyi kaydet (`save`).

---

## 3. Kod Yazım Standartları (C#)

- **Yorum Satırı Yasak:** Yeni yazılan veya düzenlenen C# kodlarında hiçbir türde yorum satırı (`//`, `/* */`, `///`) **kullanma**. Kod kendini açıklayan net değişken ve metot isimleriyle yazılmalıdır.
- **Mevcut Mimariye Uyum:**
  - Yeni Input System (`UnityEngine.InputSystem`) kullan; eski `UnityEngine.Input` sınıfını kullanma.
  - Kullanıcıya dönük tüm yeni metinler için `LocalizationManager` üzerinden hem **Türkçe (TR)** hem **İngilizce (EN)** karşılıkları ekle.
  - Silah viewmodel katmanı (`WeaponViewmodel`, Layer 8) ve `WeaponCamera` overlay kurgusunu bozma.

---

## 4. Oynanış ve Bulmaca Kuralları

- **Tek Kullanımlık Kaynak Standardı:** Tüm kaynak nesnelerinde (`Source Box` / `PropertyReceiver`) `isSourceOnly = true` ve `infiniteSource = false` ayarla. Oyuncunun geri çekme (Reclaim) veya takas (`Swap`) yoluyla bulmacayı her zaman çözebileceğinden emin ol; yumuşak kilit (softlock) bırakma.
- **Tutorial Kuralları:**
  - Tüm bölümlerde `TutorialPanelController` üzerinde `hidePanelWhenFinished = true` ayarla.
  - Bölüm çözümünde `Swap` mekaniği zorunlu değilse `SwapAnyProperty` tetikleyicisi veya takas yönergesi ekleme.
  - Oyuncunun kendi ağırlığı (`playerSimulatedMass = 70`) nedeniyle erken tetiklenen basınç plakası adımları yerine `ZoneTrigger.prefab` (`ManualTrigger`) kullan.

---

## 5. 3D Bulmaca Level Design İlkeleri

- **Düz Şerit / Tek Eksen ve Ölü Alan Yasağı:** Bölümleri tek bir eksen (`+Z`) boyunca uzanan düz koridorlar halinde tasarlama. 90° L-dönüşler, 180° U-geri dönüşler, merkezi avlular (hub), kot farkları, alt geçitler ve köprülerle çok yönlü mekanlar kurgula. Dönüş dirseklerinde veya köşelerde geniş boşluk (ölü alan) bırakma; buraları camlı iç avlu, ışık kuyusu, seyir köprüsü veya kot farkıyla değerlendir.
- **Görüş Hattı (Sightlines & Framing):** Oyuncu bir alana girdiğinde çıkış kapısını, basınç plakalarını ve kullanacağı kaynak/hedef blokları tek bakışta okuyabilmelidir.
- **Dikeylik ve Görsel İpuçları:** `Prop_JumpPad`, `Prop_Water` ve `Prop_SpeedBoost` rampaları için yükseklik ve boşluk mesafelerini oyuncu hareket parametrelerine (`jumpHeight = 1.2`, `JumpPad = 14`, `SpeedBoost = 1.5`) uygun ve affedici ölçekte tut.
- **Güvenli Yeniden Doğma:** Oyuncunun veya taşınabilir kasaların düşebileceği her boşluğun altına `PitRespawnZone.prefab`, uzun veya çok aşamalı bölümlerin ara geçişlerine ise `CheckPoint.prefab` yerleştir.
- **Z-Fighting ve Yüzey Çakışması Yasağı:** Yan yana, üst üste veya köşelerde birleşen iki duvar, zemin, platform veya trim bloğunun yüzeyleri kesinlikle aynı düzlemde çakışmamalı (`Z-fighting`) ve iç içe girmemelidir. Blokları kenar kenara tam sıfır (`flush`, ör. `pos + scale/2 == next_pos - next_scale/2`) hizala ya da köşe birleşimlerinde en az `0.02m` kalınlık/yükseklik farkı (`offset`) bırak.