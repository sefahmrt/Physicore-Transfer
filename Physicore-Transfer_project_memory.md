# Physicore-Transfer — Güncel Proje Hafızası (`Physicore-Transfer_project_memory.md`)

## 1. Proje Künyesi ve Teknik Altyapı

- **Son Güncelleme Tarihi:** 15 Aralık 2026 (`2026-12-15`)
- **Unity Sürümü:** `6000.6.11f1` (`34837772f4f8`)
- **Render Pipeline:** **Universal Render Pipeline (URP) `17.6.0`** (`com.unity.render-pipelines.universal`)
  - Aktif Pipeline Varlıkları: `Assets/Settings/PC_RPAsset.asset` (`PC_Renderer.asset`) ve `Mobile_RPAsset.asset` (`Mobile_Renderer.asset`), `DefaultVolumeProfile.asset`
  - Özel Proje Shader'ları: `PropertyTransition.shader` (`Physicore-Transfer/PropertyTransition`), `StylizedWater.shader` (`Physicore-Transfer/StylizedWater`), `SimpleOutline.shader`
- **Temel Paketler:**
  - **Input System:** `com.unity.inputsystem` (`1.20.1`) — Yeni Input System (`Keyboard.current`, `Mouse.current`, `InputSystem_Actions.inputactions`)
  - **UI:** `com.unity.ugui` (`2.6.0`) & **TextMesh Pro**

---

## 2. `Assets/_Project/` Klasör ve Dosya Ağaç Yapısı

```text
Assets/_Project/
├── PlayerAnimator.controller
├── TeddyAnimator.controller
├── Art/
│   ├── character.fbx
│   ├── Crate.fbx
│   ├── Door.fbx
│   ├── idle.fbx
│   ├── jump.fbx
│   ├── PressurePlate.fbx
│   ├── PropertyGun.fbx
│   ├── run.fbx
│   ├── TeddyBear.fbx
│   ├── walk.fbx
│   ├── Materials/
│   │   ├── BearAçıkKahverengi.mat
│   │   ├── BearKoyuKahverengi.mat
│   │   ├── CreateDıs.mat
│   │   ├── CreateIc.mat
│   │   ├── DurumIsik.mat
│   │   ├── Glass.mat
│   │   ├── Ground.mat
│   │   ├── Kapi.mat
│   │   ├── KapiCam.mat
│   │   ├── KapiIskelet.mat
│   │   ├── Mat_BarrierNeutral.mat
│   │   ├── Mat_ChuteBlock.mat
│   │   ├── Mat_EnergyCore.mat
│   │   ├── Mat_GoalBeacon.mat
│   │   ├── Mat_GoalPad.mat
│   │   ├── Mat_GunGlass.mat
│   │   ├── OutlineMat.mat
│   │   ├── PPlateButton.mat
│   │   ├── PPlateGround.mat
│   │   ├── PropertyTransition.shader
│   │   ├── SimpleOutline.shader
│   │   ├── StylizedWater.shader
│   │   └── Water.mat
│   └── Sprites/
│       ├── arrow.png
│       ├── lock.png
│       ├── play.png
│       └── reset.png
├── Audio/
│   ├── Physicore-Transfer_Audio_List.csv
│   ├── Music/
│   │   ├── MUS_Gameplay.wav
│   │   └── MUS_MainMenu.wav
│   └── SFX/ (51 adet .wav efekt ve ambiyans klibi)
├── Prefabs/
│   ├── LevelElements/
│   │   ├── FragileBarrier.prefab
│   │   ├── PitRespawnZone.prefab
│   │   ├── ReceiverRamp.prefab
│   │   └── WaterBlock.prefab
│   ├── AudioManager.prefab
│   ├── Base.prefab
│   ├── CheckPoint.prefab
│   ├── Crate Area.prefab
│   ├── Crate.prefab
│   ├── Door.prefab
│   ├── Goal Zone.prefab
│   ├── InitialSpawnPoint.prefab
│   ├── LevelFlowCanvas.prefab
│   ├── MainCanvas.prefab
│   ├── Player.prefab
│   ├── PressurePlate.prefab
│   ├── SettingsPanel.prefab
│   ├── Source Area.prefab
│   ├── Source Box.prefab
│   ├── SourcePad.prefab
│   └── ZoneTrigger.prefab
├── Properties/
│   ├── PhysMat_HighFriction.physicMaterial
│   ├── PhysMat_Slippery.physicMaterial
│   ├── Prop_Fragile.asset
│   ├── Prop_JumpPad.asset
│   ├── Prop_Slippery.asset
│   ├── Prop_SpeedBoost.asset
│   └── Prop_Water.asset
├── Resources/
│   └── DefaultShatterConfig.asset
├── Scenes/
│   ├── Level1.unity
│   ├── Level2.unity
│   ├── Level3.unity
│   ├── Level4.unity
│   ├── Level5.unity
│   ├── Level6.unity
│   ├── Level7.unity
│   ├── Level8.unity
│   ├── MainMenu.unity
│   └── TestScene.unity
└── Scripts/
    ├── Core/
    │   ├── AudioManager.cs
    │   ├── IActivatable.cs
    │   ├── IInteractable.cs
    │   ├── LocalizationManager.cs
    │   ├── SceneFlowManager.cs
    │   ├── SettingsManager.cs
    │   └── TutorialZoneTrigger.cs
    ├── Editor/
    │   ├── SfxEntryDrawer.cs
    │   └── TutorialStepDataDrawer.cs
    ├── Mechanics/
    │   ├── CheckpointZone.cs
    │   ├── GoalBeaconAnimator.cs
    │   ├── GrabbableObject.cs
    │   ├── InteractableOutline.cs
    │   ├── LevelGoalZone.cs
    │   ├── PitRespawnZone.cs
    │   ├── PressurePlate.cs
    │   ├── PropertyDefinition.cs
    │   ├── PropertyGun.cs
    │   ├── PropertyReceiver.cs
    │   ├── RespawnableObject.cs
    │   ├── ShatterConfig.cs
    │   ├── ShatterEffect.cs
    │   ├── SlidingDoor.cs
    │   └── WaterVolumeEffect.cs
    ├── Player/
    │   ├── FirstPersonController.cs
    │   └── PlayerInteraction.cs
    └── UI/
        ├── InteractionUI.cs
        ├── LevelCardView.cs
        ├── LevelFlowController.cs
        ├── MainMenuCameraOrbit.cs
        ├── MainMenuController.cs
        ├── RuntimeUIBuilder.cs
        ├── ScreenFader.cs
        ├── SettingsMenuUI.cs
        ├── TutorialPanelController.cs
        └── UiButtonHoverSfx.cs
```

---

## 3. Build Sahne Listesi ve Sırası (`ProjectSettings/EditorBuildSettings.asset`)

Tüm sahneler derlemeye dahildir (`enabled: 1`):

| Build Index | Sahne Adı | Sahne Yolu | Durum | GUID |
| :---: | :--- | :--- | :---: | :--- |
| **0** | `MainMenu` | `Assets/_Project/Scenes/MainMenu.unity` | Aktif (`1`) | `f73cf6503071faf7cc9d69aff122b2b6` |
| **1** | `Level1` | `Assets/_Project/Scenes/Level1.unity` | Aktif (`1`) | `2701d78934a8c7520b251144da2c2b1d` |
| **2** | `Level2` | `Assets/_Project/Scenes/Level2.unity` | Aktif (`1`) | `8ac25864ee0a17a89a6dc4c52adca361` |
| **3** | `Level3` | `Assets/_Project/Scenes/Level3.unity` | Aktif (`1`) | `4d7b3675eafe718b6e9df1e5765ea44b` |
| **4** | `Level4` | `Assets/_Project/Scenes/Level4.unity` | Aktif (`1`) | `77819473bfe5d9d4386871e94e02759c` |
| **5** | `Level5` | `Assets/_Project/Scenes/Level5.unity` | Aktif (`1`) | `85e0a3966791c234bb83c1e40a7d0c75` |
| **6** | `Level6` | `Assets/_Project/Scenes/Level6.unity` | Aktif (`1`) | `4c89daf62c216ed4eb6cef5347f6e160` |
| **7** | `Level7` | `Assets/_Project/Scenes/Level7.unity` | Aktif (`1`) | `ded06688ff7777841a67f979e7b4eb8d` |
| **8** | `Level8` | `Assets/_Project/Scenes/Level8.unity` | Aktif (`1`) | `203612091d9ce88428d027d2e32b658d` |
| **9** | `TestScene` | `Assets/_Project/Scenes/TestScene.unity` | Aktif (`1`) | `99c9720ab356a0642a771bea13969a05` |

---

## 4. `PropertyDefinition` Asset'leri ve Fizik Varlıklarının Teknik Özeti

`PropertyDefinition` (`ScriptableObject`), nesnelere silahla çekilip aktarılabilen (`ObjectPropertyType`) tüm özellikleri tanımlar. `LocalizationManager.GetPropertyName()` çalışma zamanında `propertyType` üzerinden yerelleştirilmiş TR/EN ismi döndürür.

### 4.1. Genel Özellik Tablosu

| Asset Adı | `propertyType` (Enum) | `displayName` (TR / EN Lokal) | `propertyColor` (RGBA / Hex) | `physicsMaterial` | `effectStrength` | `breakImpactVelocity` |
| :--- | :--- | :--- | :--- | :--- | :---: | :---: |
| **`Prop_SpeedBoost`** | `SpeedBoost` (`1`) | `Speed Up` (`Hızlanma` / `Speed Boost`) | `(1.000, 0.691, 0.000, 1)` (`#FFB000`) | Yok (`null`) | `1.5` | `6` |
| **`Prop_JumpPad`** | `JumpPad` (`2`) | `Jump Boost` (`Zıplama` / `Jump Pad`) | `(0.224, 1.000, 0.078, 1)` (`#39FF14`) | Yok (`null`) | `14` | `6` |
| **`Prop_Slippery`** | `Slippery` (`3`) | `İce` (`Buz` / `Ice`) | `(0.637, 1.000, 0.963, 1)` (`#A2FFF6`) | `PhysMat_Slippery` | `1` | `6` |
| **`Prop_Fragile`** | `Fragile` (`4`) | `Fragile` (`Kırılgan` / `Fragile`) | `(0.724, 0.000, 1.000, 1)` (`#B900FF`) | Yok (`null`) | `12` | `7` |
| **`Prop_Water`** | `Water` (`5`) | `Su` (`Su` / `Water`) | `(0.000, 1.000, 0.950, 1)` (`#00FFF2`) | Yok (`null`) | `15` | `6` |

> **Not:** Hiçbir asset'te harici `breakEffectPrefab` atanmamıştır (`{fileID: 0}`); kırılma görseli prosedürel `ShatterEffect` + `Resources/DefaultShatterConfig.asset` üzerinden üretilir.

### 4.2. Özellik Bazlı Teknik Davranışlar

1. **`Prop_JumpPad` (`ObjectPropertyType.JumpPad`)**
   - Oyuncu yüzeye üstten (`hit.normal.y >= 0.35f`) temas ettiğinde otomatik dikey sekme uygular (`baseStrength = 14`, ardışık sekmelerde `bounceDamping = 0.65`, `minBounceVelocity = 2.5`, `0.15s` cooldown).
   - Oyuncu yüzeydeyken `Space` tuşuna basarsa sönümlenmemiş tam `effectStrength` (`14 m/sn`) hızıyla zıplar.
2. **`Prop_SpeedBoost` (`ObjectPropertyType.SpeedBoost`)**
   - Oyuncu yüzeye bastığında yatay hız çarpanını `Mathf.Max(1.5f, effectStrength)` (`1.5x`) ve ivme çarpanını `2.2x` yapar (`surfaceEffectTimer = 0.25s`), dinamik FOV genişlemesini tetikler.
   - Eğimli bir rampadan yüksek hızla ayrılındığında (`TryTriggerBoostRampLaunch`, yerden yükseklik `>= 0.65m`) eğim açısına bağlı yukarı fırlatma (`rampLaunchUpwardBoost = 0.35`) ve havada süzülme yerçekimi azaltması (`boostAirGravityMultiplier = 0.45`) devreye girer.
3. **`Prop_Slippery` (`ObjectPropertyType.Slippery`)**
   - Hedef nesnenin tüm `Collider`'larına `PhysMat_Slippery` (`dynamicFriction: 0`, `staticFriction: 0`, `bounciness: 0`, `frictionCombine: Minimum (2)`, `bounceCombine: Maximum (3)`) atar.
   - Özellik uygulanır uygulanmaz `PropertyReceiver.WakeNearbyBodiesForSlippery()` ile yakın çevredeki uyuyan `Rigidbody`'leri uyandırır ve hafif yerçekimi ivmesi (`0.08g`) vererek eğimli yüzeydeki kasaların anında kaymaya başlamasını sağlar.
   - Oyuncu buz zemine bastığında hız çarpanı `1.15x`, ivmelenme/frenleme kontrolü ise `0.08x` olur (kayma hissi).
4. **`Prop_Fragile` (`ObjectPropertyType.Fragile`)**
   - Fiziksel çarpışma hızı (`OnCollisionEnter` -> `collision.relativeVelocity.magnitude`) veya oyuncunun yüksekten düşme hızı (`peakFallSpeed`) `breakImpactVelocity` (`7 m/sn`) eşiğine ulaştığında nesneyi parçalar (`Shatter`).
   - `DefaultShatterConfig.asset` değerleri: `maxPieces: 12`, `pieceMass: 0.25`, `useVolumeBasedMass: true`, `explosionForce: 1.6`, `explosionRadius: 1.8`, `upwardModifier: 0.25`, `torqueMultiplier: 0.6`, `inheritVelocity: 0.8`, `pieceLifetime: 1.4s`, `shrinkDuration: 0.4s`.
5. **`Prop_Water` (`ObjectPropertyType.Water`)**
   - Üzerinde `WaterVolumeEffect` bulunan blok veya kasaları içine girilebilen, yüzülebilen ve kaldırma kuvveti uygulayan dinamik su hacmine dönüştürür.
   - `Prop_Water.asset` özel su parametreleri:
     - `waterBuoyancyForce`: `20` (varsayılan 18'den yükseltilmiş kaldırma ivmesi)
     - `waterLinearDrag`: `3.2`, `waterAngularDrag`: `3`, `waterSurfaceTension`: `0.75`
     - `swimSpeedMultiplier`: `0.62`, `swimUpSpeed`: `5`
     - `swimPlungeRetention`: `0.55`, `swimMaxPlungeSpeed`: `9`
     - `swimFloatImmersion`: `0.5` (oyuncu boşta dururken vücudunun yarısı su altında dengelenir)
     - `swimVaultMultiplier`: `1.05`, `swimBreachResistance`: `5`
6. **Yardımcı Fizik Materyali — `PhysMat_HighFriction`**
   - `dynamicFriction: 0.85`, `staticFriction: 0.9`, `bounciness: 0`, `frictionCombine: Average (0)` — Kasaların ve standart yüzeylerin kaymadan stabil durması için kullanılır.

---

## 5. Güncel Sistemlerin Mimari Özeti

### 5.1. `WaterVolumeEffect` & Su Mekaniği (`FirstPersonController` + `StylizedWater.shader`)
- **Durum Senkronizasyonu (`SyncWaterState`):** `PropertyReceiver.OnPropertyChanged` olayını dinler. Aktif özellik `ObjectPropertyType.Water` olduğunda (ve `isSourceOnly == false` ise) `EnableWaterState()` çalışır: tüm `Collider`'lar `isTrigger = true` yapılır, `Rigidbody` kinematik hale getirilir, `InteractableOutline` kapatılır, mesh'ler dalga deformasyonu için çalışma zamanında `Subdivide` (`meshSubdivisions = 3`) ile bölünür ve `Physicore-Transfer/StylizedWater` shader'lı materyaller atanır.
- **Taşınabilir Su Kasası (`isSolid` Geçişi):** Su özelliğine sahip bir `GrabbableObject` oyuncu tarafından `[E]` ile tutulduğunda `PlayerInteraction` -> `PrepareForPickup()` çağrılır ve su geçici olarak katılaşır (`SetSolid(true)`). Bırakıldığında veya fırlatıldığında fiziksel olarak düşer, çarpışma ezilmesi (`deformLocalAxis`, `deformAmount` yay simülasyonu) ve çalkalanma (`slosh`, `agitation`) gösterir; `restDelay` (`0.4s`) boyunca hareketsiz kaldığında tekrar içine girilebilir sıvı hacme (`SetSolid(false)`) döner. Oyuncu içindeyken katılaşırsa sıkışmayı önlemek için `ResolvePlayerOverlap()` ile çarpışma geçici olarak yoksayılır.
- **Kaldırma Kuvveti ve Akışkan Fiziği (`ApplyWaterForces`):** `FixedUpdate` içinde `OverlapBoxNonAlloc` ile hacim içindeki `Rigidbody`'leri tarar. Her collider'ın hacmini (`EstimateVolume`) hesaplayıp 8 alt örnekleme noktasında dalgalı yüzey yüksekliğine (`GetSurfaceHeight`) göre batma oranı (`submersion`), kaldırma kuvveti (`waterBuoyancyForce`), doğrusal + karesel direnç (`quadraticDrag`), su hattı yüzey gerilimi sönümlemesi (`waterSurfaceTension`) ve denge sönümlemesi (`settleDamping`) uygular. Suya giriş/çıkış kinetik enerjisine göre 4 kanallı halka dalga (`SplashSlot` -> `_Impact0..3`) üretir.
- **Oyuncu Yüzme, Dalış ve Sudan Çıkış (`CheckPlayerSubmersion` & `FirstPersonController`):** Oyuncu sınırlarından 7 nokta örneklenerek su yüzeyiyle kesişim ölçülür ve `FirstPersonController.SetWaterState()` çağrılır. Suda `[SPACE]` yukarı yüzme (`swimUpSpeed`), `[LEFT CTRL]` aşağı dalış (`-swimUpSpeed * 0.8f`), tuş bırakıldığında ise `swimFloatImmersion` hattında sinüzoidal salınımla dengede kalma sağlar. Yüzeye yakınken (`vaultHeadDepth = 0.4m`) `[SPACE]` basılıysa `PerformWaterVault` ile sudan dışarı sıçrama yapılır. Kamera su yüzeyinin altına indiğinde `RuntimeUIBuilder` ile tam ekran `UnderwaterOverlayCanvas` filtresi açılır, FOV daralır (`underwaterFovScale = 0.94`) ve su altı kamera salınımı (`HandleWaterCameraSway`) devreye girer.

- **Su Yüzeyi & Dalga Ayarları (`StylizedWater.shader` & `Player.prefab`):** `StylizedWater.shader` içinde dalga genliği `_WaveStrength` değeri `0.035` → `0.1` olarak artırıldı ve yan yüzeylerde de dalgalanmanın belirgin olması için `topWeight` katsayısı `0.6 + 0.4 * saturate(worldDir.y)` şeklinde güncellendi. `Player.prefab` üzerindeki boşta yüzme salınımı (`idleFloatWaveAmplitude: 0.09`, `idleFloatWaveFrequency: 1.3`) daha sakin ve doğal bir ritme çekildi.

### 5.2. `PropertyGun`, `Player.prefab` Hiyerarşisi ve `WeaponCamera`
- **İkinci Kamera (`WeaponCamera` — URP Overlay) & `WeaponViewmodel` Katmanı:** `ProjectSettings/TagManager.asset` içinde Layer 8 olarak `WeaponViewmodel` tanımlandı. `Player.prefab` altındaki `MainCamera` (`m_CameraType = 0`) `WeaponViewmodel` katmanını dışlarken, Camera Stack'ine çocuk obje olarak eklenen **`WeaponCamera`** (`m_CameraType = 1` / Overlay, `CullingMask = WeaponViewmodel`, `near = 0.01`, `far = 10`, `FOV = 70`) yalnızca silahı çizer; böylece silah duvar veya nesnelerin içine girmeden her zaman önde render edilir.
- **`PropertyGun` Hiyerarşisi (Layer 8 — `WeaponViewmodel`):** `PropertyGun` kökü ve tüm alt parçaları (`GunBody`, `GlassShell`, `EnergyCore`, `CoreFront`, `CoreBack`, `FunnelMuzzle`, `MuzzlePoint`, `BackPoint`, `Trigger`) `WeaponViewmodel` katmanına taşındı.
- **3 Temel Aksiyon:**
  - **Absorb (`[Sağ Tık]`, silah boş + hedefte özellik var):** Hedeften özelliği `ExtractProperty(hitPoint)` ile çeker (`SfxId.GunAbsorb`), hedef noktadan namluya doğru Bezier kavisli `AbsorbStreamEffect` (`LineRenderer` + iç `Core` çizgisi) oynatır, silah çekirdeğinde önden arkaya `Physicore-Transfer/PropertyTransition` dalgası başlatır ve `-4°` FOV darbesi uygular.
  - **Swap (`[Sağ Tık]`, silah dolu + hedefte özellik var):** Hedefteki özelliği çekerken aynı anda silahtaki mevcut özelliği hedefe `ApplyProperty(storedProperty, hitPoint)` ile yazar (`SfxId.PropertySwap`). Tek kullanımlık kaynakların olduğu bulmacalarda (Level 5 ve Level 6) kilit mekaniktir.
  - **Release / Inject (`[Sol Tık]`, silah dolu + hedef boş):** Silahtaki özelliği boş `PropertyReceiver` hedefine aktarır (`SfxId.GunRelease`), namludan hedefe `ReleaseStreamEffect` çizer, çekirdeği arkadan öne boş rengine döndürür ve `+6°` FOV darbesi verir.
- **Hedefleme & Geçersiz Aksiyon Geri Bildirimi:** `Physics.RaycastNonAlloc` ile mesafeye göre sıralı tarama yapar; üzerinde `PropertyReceiver` olmayan `isTrigger` alanlarını (ör. `TutorialZoneTrigger`) delip arkadaki nesneyi vurabilir, katı engellerde durur. Boş hedefe çekme veya geçersiz yere aktarma denendiğinde `SfxId.GunInvalid` çalar ve silah orta pivot etrafında sönümlü sağ-sol sallanma (`EvaluateInvalidWobble`) yapar.
- **Electric Tether (Elektrik Bağı):** `PlayerInteraction` bir `GrabbableObject` tutarken silah ateşlemesi devre dışı kalır ve `LateUpdate` içinde namlu ucundan tutulan nesnenin yakalama noktasına yay-kütle (`SimulateSpring`) fiziğiyle gecikmeli, Perlin gürültülü ve enerji darbeli çift katmanlı kübik Bezier elektrik bağı (`_ElectricTether`) çizilir.

### 5.3. `PropertyReceiver` (Özellik Alıcı, Kaynak Modları ve Geçiş Dalgası)
- **Kaynak Modları:**
  - Normal Alıcı (`isSourceOnly = false`): Aldığı özelliğin rengini, fizik materyalini (`PhysicsMaterial`) ve mekanik etkisini (`IsEffectActive = true`) uygular.
  - Tek Kullanımlık Kaynak (`isSourceOnly = true, infiniteSource = false`): Üzerindeki özellik fiziksel olarak çalışmaz (`IsEffectActive = false`); çekildiğinde boşalır, tekrar özellik bırakılabilir veya `Swap` yapılabilir.
  - Sınırsız Kaynak (`isSourceOnly = true, infiniteSource = true`): Özellik çekildiğinde tükenmez, yalnızca görsel çekilme dalgası oynatır ve özelliği kopyalayarak verir.
- **Görsel Dalga (`Physicore-Transfer/PropertyTransition`):** Başlangıçta nesnenin materyallerini önbelleğe alır (`MaterialSlot`) ve `Physicore-Transfer/PropertyTransition` shader'ına geçirir. Özellik aktarılırken vuruş noktasından (`_HitPoint`) dışa doğru büyüyen, özellik çekilirken dıştan vuruş noktasına doğru kapanan (`_InvertDirection = 1`) parlak kenarlı (`_EdgeGlowColor`) küresel renk geçiş dalgası oynatır.
- **Kırılgan Çarpışma:** Aktif özellik `Fragile` iken çarpışma hızı `breakImpactVelocity` değerini aşarsa tutulan nesneyi bıraktırır, `ShatterEffect.Shatter(impactPoint)` çağırır, `SfxId.ObjectBreak` çalar, statik `PropertyReceiver.OnAnyShattered` olayını tetikler ve objeyi yok eder.

### 5.4. `ShatterEffect` & `ShatterConfig` (Prosedürel 3B Voronoi Parçalanma)
- Harici kırık model gerektirmeden çalışma zamanında nesnenin yerel `Bounds` kutusunu **3B Voronoi hücrelerine** bölerek konveks kırık parçalar (`ShatterPiece`) üretir.
- ** Kırılma Tohumları (`GenerateFractureSeeds`):** Parçaların `%50`'sini çarpma noktası (`localImpact`) çevresinde yoğunlaştırır (küçük parçalar), kalanını hacme dağıtır; ince duvar/plaka (`isSlab`) geometrilerinde tohumları ince eksen merkezinde tutarak bozuk yüzey oluşumunu engeller.
- **Konveks Düzlem Kırpma (`ClipConvexPolyhedron`):** Her Voronoi hücresini komşu tohumların orta dikme düzlemleriyle kırpar, kesişim kapaklarını (`SortCapVerticesCCW`) oluşturur, tetrahedron toplamıyla gerçek hacim ve ağırlık merkezini (`BuildShardMeshFromFaces`) hesaplar ve kutu projeksiyonlu UV üretir.
- **Fizik ve Temizlik (`ShatterCleanupRunner`):** Parçalar hacimleriyle orantılı kütle alır, kendi aralarındaki çarpışmalar kapatılır (`IgnoreSelfPieceCollisions`), `Resources/DefaultShatterConfig` (veya `overrideGlobalConfig`) ayarlarına göre patlama hızı ve tork uygulanır. Bağımsız `ShatterCleanupRunner` objesi `pieceLifetime` sonunda parçaları `shrinkDuration` süresince küçülterek hem GameObject'leri hem de çalışma zamanı `Mesh` örneklerini bellek sızıntısı bırakmadan temizler.

### 5.5. `TutorialPanelController` & Tetikleyiciler (`TutorialZoneTrigger`, `TutorialStepDataDrawer`)
- Sahne bazlı adım listesini (`List<TutorialStepData>`) TR/EN başlık ve açıklamalarla (`ADIM X / N` / `STEP X / N`) gösterir; adım tamamlandığında başlığı geçici olarak `"TAMAMLANDI!"` / `"COMPLETED!"` yapıp `nextStepDelay` (`0.45s`) sonra sıradaki adıma geçer (`SfxId.TutorialPopup` çalar). Son adımda `finishDelay` (`1.2s`) sonra paneli gizler (`hidePanelWhenFinished = true` ayarı `Level1`–`Level6` genelinde, son güncellemede özellikle `Level3`–`Level6` dahil edilerek tüm bölümlerde etkinleştirildi).
- **Erken Tetiklenme Düzeltmesi (`ManualTrigger` Geçişi):** Oyuncunun kendi ağırlığı (`playerSimulatedMass = 70`) ile basınç plakasının üzerinden yürürken erken tamamlanan `ActivatePressurePlate` tutorial adımları, ilgili bölgelere yerleştirilen `ManualTrigger` (`TutorialZoneTrigger`) alanlarıyla değiştirildi.
- **9 `TutorialTriggerType` Tetikleyicisi:**
  1. `MoveWithWASD` (`0`): `Update` içinde W/A/S/D tuşlarından birine basılması.
  2. `JumpWithSpace` (`1`): `FirstPersonController.IsGrounded == false` olması (yerden ayrılma).
  3. `AbsorbAnyProperty` (`2`): `PropertyGun.OnStoredPropertyChanged` olayında silahın `null` -> dolu duruma geçmesi.
  4. `ReleaseAnyProperty` (`3`): `PropertyGun.OnStoredPropertyChanged` olayında silahın dolu -> `null` duruma geçmesi.
  5. `SwapAnyProperty` (`4`): `PropertyGun.OnStoredPropertyChanged` olayında silah doluyken farklı bir özellikle (`previous != null && newProp != null && previous != newProp`) değişmesi.
  6. `GrabOrThrowObject` (`5`): `GrabbableObject.OnAnyGrabbed` veya `GrabbableObject.OnAnyThrown` statik olaylarının tetiklenmesi.
  7. `BreakAnyObject` (`6`): `PropertyReceiver.OnAnyShattered` statik olayının tetiklenmesi.
  8. `ActivatePressurePlate` (`7`): Adıma atanan hedef `targetPressurePlate.IsPressed == true` olması.
  9. `ManualTrigger` (`8`): Oyuncunun sahnedeki hedef `TutorialZoneTrigger` (`targetManualTrigger`, `oneShot` destekli trigger collider) alanına girmesi veya koddan `TryCompleteManualStep` çağrılması.
- **`TutorialStepDataDrawer` (`Editor`):** Inspector'da yalnızca `ActivatePressurePlate` seçiliyken `targetPressurePlate`, `ManualTrigger` seçiliyken `targetManualTrigger` alanını çizerek temiz bir seviye tasarım arayüzü sunar.

### 5.6. `LevelFlowController` (Bölüm Akışı, HUD, Checkpoint, Pause ve Süre Rekoru)
- **Sahne Çözümleme (`ResolveSceneDefaults`):** Aktif sahne adından (`Level1`..`Level8` veya `TestScene`) `levelNumber` ve derlemedeki bir sonraki sahneyi (`nextSceneName`) otomatik çözümler.
- **HUD ve Nişangah:** Sol üstte `PropertyGun` haznesindeki aktif özelliğin adını ve rengini (`gunStatusText`, `gunStatusAccent`), üst ortada çalışma zamanında oluşturduğu `MM:SS` bölüm sayacını (`EnsureHudTimer`), sağ üstte kontrol ipuçlarını ve merkezde `SettingsManager` ile özelleştirilebilen 3 farklı nişangah şeklini (`Nokta`, `Artı`, `Halka`, boyut ve renk) yönetir.
- **Checkpoint ve Yeniden Başlatma (`[R]`):** `CheckpointZone` tetiklendiğinde konum ve rotasyon hem örnekte hem de statik alanlarda (`savedCheckpointScene`, `savedCheckpointPosition`) saklanır. Oyuncu çukura düşerse (`PitRespawnZone`) anında `TeleportTo` ile aktif noktaya ışınlanır; `[R]` tuşuyla sahneyi sıfırladığında ise tüm bulmaca nesneleri sıfırlanırken oyuncu son alınan `CheckpointZone` noktasından başlar.
- **Duraklatma (`[ESC]`) ve Bölüm Tamamlama (`LevelGoalZone`):** `[ESC]` açık ayarlar menüsü varsa önce onu kapatır, yoksa oyunu duraklatır (`Time.timeScale = 0`). `LevelGoalZone`'a ulaşıldığında `MainMenuController.UnlockLevel(levelNumber + 1)` ile sonraki bölümü açar, `PlayerPrefs` üzerinde `Physicore-Transfer_BestTime_<N>` anahtarıyla en iyi süreyi karşılaştırıp yeni rekor varsa kaydeder ve tamamlama ekranını açar.

### 5.7. `MainMenuController` (`LevelCardView` & `MainMenuCameraOrbit`)
- **Bölüm İlerlemesi ve Sayfalama:** `PlayerPrefs` üzerindeki `Physicore-Transfer_UnlockedLevel` anahtarıyla (varsayılan `1`) açık bölümleri takip eder; `ResetLevelProgress()` hem bölüm kilidini hem de `Physicore-Transfer_BestTime_1..10` kayıtlarını sıfırlar.
- **Dinamik Kart Üretimi:** `EnsureDefaultLevels()` ile `Level1`–`Level8` varsayılan kart verilerini sahnedeki Inspector listesiyle birleştirir (derlemede olan yeni bölümleri otomatik ekler). Tek bir `LevelCardView` şablonundan kartları çoğaltır ve sayfa başına `CardsPerPage = 3` kart gösterecek şekilde (`1/3`, `2/3`, `3/3`) ileri/geri sayfa navigasyonu sunar. Her kart için Inspector özel TR/EN metinlerini (`useCustomInspectorText`) veya `LocalizationManager` anahtarlarını destekler.
- Arka planda `MainMenuCameraOrbit` kamerayı sahne merkezindeki hedef etrafında sabit hızla döndürür.

### 5.8. `LocalizationManager` & Yardımcı Çekirdek Sistemler
- **`LocalizationManager`:** `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` ile sahne yüklenmeden otomatik oluşan `DontDestroyOnLoad` singleton'dır. `Physicore-Transfer_Language` (`PlayerPrefs`) üzerinde **Türkçe (`0`, varsayılan)** ve **İngilizce (`1`)** dil seçimini saklar. Menü, bölüm kartları (Level 1–8), HUD, etkileşim istemleri, özellik adları ve tüm ayarlar sekmelerini kapsayan yerleşik sözlük (`Table`), Türkçe büyük harf dönüşümü (`tr-TR` `CultureInfo`, ör. `İ` / `I`) ve anlık arayüz yenilemesi için `OnLanguageChanged` olayı içerir.
- **`SettingsManager` & `SettingsMenuUI`:** Görüntü (Ekran modu, Çözünürlük, V-Sync, FPS limiti, Kalite, FOV `60-100`, Dinamik FOV, `_Physicore-TransferBrightness` shader globali + `RenderSettings.ambientIntensity`), Ses (Master, SFX, Müzik), Kontroller (Fare hassasiyeti, Dikey eksen ters çevirme, Basılı tut / Aç-Kapa koşma modu, Head Bob) ve Genel (Dil, Nişangah şekli/boyutu/rengi, HUD görünürlüğü ve ölçeği) ayarlarını `PlayerPrefs`'te saklar ve canlı olaylarla uygular.
- **`AudioManager`, `AudioManager.prefab`, `SceneFlowManager` & `ScreenFader`:** `AudioManager` (`Assets/_Project/Prefabs/AudioManager.prefab` ve `Assets/_Project/Audio/` altındaki müzik/SFX varlıklarıyla) 12 kanallı `AudioSource` havuzu, 2B/3B rastgele klip/pitch destekli genişletilmiş `SfxId` (ayak sesleri, zıplama pedi, hızlanma, su sıçraması/yüzme/sualtı döngüsü, kırılgan çatlama, taşıma döngüsü, UI hover/tıklama/kilitli tıklama/kaydırıcı, duraklatma, yeni rekor vb.) ve döngüsel ambiyans kanallarıyla çalışır. `UiButtonHoverSfx` UI butonlarına hover sesi ekler; `SfxEntryDrawer` Inspector'da her SFX kaydını enum adıyla başlıklandırır. `SceneFlowManager`, otomatik oluşturulan `ScreenFader` (`0.35s` kararma/açılma geçişi) üzerinden tüm sahne geçişlerini yürütür.

---

- **Birinci Şahıs Karakter Animasyonu, IK ve Kol Görünümü (`PlayerAnimator.controller`):** `character.fbx` ve animasyon klipleri (`idle.fbx`, `walk.fbx`, `run.fbx`, `jump.fbx`) ile karakter modeli eklendi. `FirstPersonArmOnlyView` yerel oyuncuda yalnızca kol mesh'ini `WeaponViewmodel` katmanında gösterip gövdeyi gölgeye (`ShadowsOnly`) alır; `CharacterWeaponAndHeadIK` baş ve el IK hedeflerini (`OnAnimatorIK`) uygular; `WeaponShoulderPivot` silah omzunu kamera eğimine göre döndürür ve el mesafesini sınırlar; `CameraHeadFollow` kamera pozisyonunu baş kemiğine yumuşakça yaklaştırır. Ayrıca `InitialSpawnPoint.prefab` eklendi.

## 6. Bölümlerin Mekanik ve Akış Özeti (Level 1 – Level 8)

### 6.1. Level 1 – Level 6 Ortak Güncellemeleri (`2026-12-11`)
- **Tek Kullanımlık Kaynak Kuralı:** Tüm bölümlerdeki (`Level1`–`Level6`) kaynak kutuları tek kullanımlık (`infiniteSource = false`) olacak şekilde standartlaştırıldı.
- **`Swap` Mekanik Temizliği:** Bulmaca çözümü için zorunlu olmayan bölümlerde `Swap` gereksinimi ve `SwapAnyProperty` tutorial tetikleyicileri kaldırıldı.
- **`LevelElements` Prefab Standardizasyonu:** Level 1–6 genelinde eşleşen sahne objeleri `Assets/_Project/Prefabs/LevelElements/` altındaki `WaterBlock`, `FragileBarrier`, `ReceiverRamp` ve `PitRespawnZone` prefablarıyla değiştirildi.
- **Tutorial İyileştirmeleri:** `Level3`–`Level6` arasında `TutorialPanelController` için `hidePanelWhenFinished = true` aktif edildi (tüm 6 bölümde tutarlı kapanış); `playerSimulatedMass = 70` sebebiyle erken tetiklenen `ActivatePressurePlate` adımları `ManualTrigger` (`TutorialZoneTrigger`) bölgeleriyle değiştirildi.

### 6.2. Bölüm Bazlı Akış

- **Level 1 — Zıplama ve Tutma (`Level1.unity`):**
  Oyuncuya temel özellik çekme (`[Sağ Tık]`), zemine aktarma (`[Sol Tık]`) ve fiziksel nesne taşıma (`[E]`) mekaniklerini öğretir. Tek kullanımlık kaynak kutusundan (`infiniteSource = false`) çekilen `Prop_JumpPad` özelliği yerdeki pede aktarılarak üst balkona zıplanır; balkondaki kasa alınıp basınç plakasına bırakılarak çıkış kapısı (`ExitDoor`) açılır.

- **Level 2 — Hız ve Buz (`Level2.unity`):**
  `Prop_Slippery` (Buz) özelliğinin hem taşınabilir kasalara hem de zemin bloklarına uygulanmasını konu alır. İlk aşamada kasaya buz özelliği verilip eğimli oluktan (`Sec1_ChuteRamp` / `ReceiverRamp`) plakaya kaydırılarak ilk kapı açılır; ikinci aşamada iki ayrı kasanın altındaki zemin blokları kayganlaştırılarak kasaların aynı anda çift basınç plakasına kayması sağlanır ve 2 aktivasyonlu kapı açılır.

- **Level 3 — Tam Ustalık (`Level3.unity`):**
  İlk dört özelliği (`Prop_Fragile`, `Prop_JumpPad`, `Prop_Slippery`, `Prop_SpeedBoost`) tek sahnede birleştirir ve son güncelleme ile **Speed Boost mekaniği + 9 adımlı tutorial akışı** (`hidePanelWhenFinished = true`) eklendi. Önce mor `Prop_Fragile` özelliği duvara (`Stg1_Barrier` / `FragileBarrier`) aktarılıp kasa fırlatılarak (`[Sol Tık]`) duvar parçalanır; ardından zıplama pedi, buzlu kaydırak kafesi (`CageDoor`) ve `SpeedLaunchRamp` hızlanma rampası üzerinden uçurum geçilerek çift plakalı final kapısı açılır.

- **Level 4 — Su Hacmi (`Level4.unity`):**
  `Prop_Water` mekaniğini tek kullanımlık kaynaklarla (`infiniteSource = false`) tanıtır ve `Prop_Fragile` + `Prop_JumpPad` ile harmanlar. İlk odada büyük `WaterBlock` suya (`WaterColumn_Elevator`) dönüştürülüp `[SPACE]` ile üst balkona yüzülür ve cam odanın duvarı suya çevrilerek içinden kasa alınır; devamında `FragileBarrier` kırılır, dalış havuzuna (`WaterPool_DiveTank`) su aktarılıp `[CTRL]` ile cam engelin altından yüzülür ve çift plakalı çıkış açılır. Zorunlu olmayan `Swap` / `SwapAnyProperty` adımları kaldırılmıştır.

- **Level 5 — Sınırlı Kaynaklar (`Level5.unity`):**
  Tümü tek kullanımlık (`infiniteSource = false`) olan `Prop_Water`, `Prop_Slippery` ve `Prop_Fragile` kaynaklarıyla geri çekme (Reclaim) ve özellik takası (`Swap`) mekaniklerini öğretir. Tırmanılan su sütunundaki su geri çekilip yan duvara aktarılır, ikinci odada oluk ucundaki `FragileBarrier` bariyerine kırılganlık ve `ReceiverRamp` rampasına buz verilerek kayan kasanın bariyeri kırıp plakaya oturması sağlanır; son odada dalış havuzundaki su geri çekilip kırılganlık kaynağıyla `[Sağ Tık]` takas edilerek iki yan oda ve çift plaka açılır.

- **Level 6 — Dikey Test Kulesi (`Level6.unity`):**
  Tek kullanımlık kaynaklarla tüm temel mekanikleri (`Prop_Water`, `Prop_JumpPad`, `Prop_SpeedBoost`, `Prop_Fragile` ve `Swap`) dikey bir kule ve üç plakalı finalde birleştirir. Zemin katta Zıplama ve Su kaynakları takas edilerek önce zıplama pediyle orta kata çıkılır, elde taşınan su orta kattaki `WaterBlock` sütuna aktarılıp üst kata yüzülür ve hızlanma rampasıyla (`SpeedLaunchRamp_L6`) uçurum aşılır; karşı odada `FragileBarrier` kasa ile parçalanıp içerideki su kaynağıyla üst platformdaki 3. kasaya ulaşılır ve 3 basınç plakası birden etkinleştirilerek `ExitDoor_L6` açılır. Son güncellemede `Level6` içindeki su sütunlarına da `ShatterEffect` bileşeni eklenmiştir.

- **Level 7 — Merkezi Avlu (`Level7.unity`):**
  Merkezi Avlu (`Hub & Spoke`) yapısından Doğu (`+X`), Batı (`-X`) ve Kuzey (`+Z`) yönlerine 90° L-dönüş ve 180° U-dönüş ile açılan 3 kanattan oluşur. Doğu kanadında tek kullanımlık `Prop_Water` ile `WaterBlock` havuzundan dalınıp `Prop_Slippery` + `ReceiverRamp` buz kaydırağıyla 1. `PressurePlate` tetiklenir; Batı kanadında geri çekilen suyla dikey sütundan çıkılıp `Prop_SpeedBoost` ve `Prop_Fragile` arasında `Swap` yapılarak hızlanma rampasından atlanır, `FragileBarrier` kırılıp avluya kısa yol açılır ve 2. `PressurePlate` etkinleştirilir; Kuzey kanadında `Prop_JumpPad` ile üst ara kata çıkılıp `Crate` üzerine `Prop_Water` aktarılıp `[E]` ile engelden geçirilir, seyir köprüsündeki 3. `PressurePlate` üzerinde su boşaltılarak 3 aktivasyonlu `MainExitDoor` ve `Goal Zone` açılır. 4 adımlı TR/EN `TutorialPanelController` (`hidePanelWhenFinished = true`), 3 `CheckPoint` ve küresel `PitRespawnZone` içerir.

- **Level 8 — Sarmal Kompleks (`Level8.unity`):**
  Açık merkezi atriyum etrafında Güney → Doğu → Kuzey → Batı → Merkez yönlerinde 90°/180° dönen 4 katlı sarmal (`Switchback`) komplekstir. Kat 1'de tek kullanımlık `Prop_Fragile` ile `FragileBarrier` kırılarak içerideki `Prop_JumpPad` ile doğu terasına zıplanır; Kat 2'de `WaterBlock` havuzundan `[Ctrl]` ile kuzey odasına dalınır, `Prop_Slippery` ve `Prop_SpeedBoost` arasında `Swap` yapılarak buzlu `ReceiverRamp` ile 1. `PressurePlate` tetiklenir ve hızlanma rampasıyla batı kulesine uçulur; Kat 3'te taşınabilir su kasası (`Crate` + `Prop_Water`) ile üst çıkıntıya tırmanılır, su geri çekilip dikey `WaterBlock` sütunundan zirve köprüsüne yüzülür; Kat 4 zirve arenasında kırılgan bariyer arkasındaki kasa kurtarılarak kalan iki plaka aktifleştirilir ve 3 aktivasyonlu `SummitExitDoor` ile `Goal Zone` açılır. 5 adımlı TR/EN `TutorialPanelController` (`hidePanelWhenFinished = true`), 3 `CheckPoint` ve küresel `PitRespawnZone` içerir.
