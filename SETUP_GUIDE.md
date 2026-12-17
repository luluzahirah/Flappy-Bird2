# Panduan Setup Proyek Flappy Bird (Unity + Android)

> **STATUS PROYEK: SUDAH JADI (ter-generate otomatis dengan Unity 2022.3.62f3)**
>
> - Scene: `Assets/Scene/splash.unity` dan `Assets/Scene/play.unity`
> - Prefab: `Assets/Prefab/PipePair.prefab`
> - Animasi: `Assets/Animasi/BirdFlap.anim` + `BirdFlap.controller`
> - Tag (`Pipe`, `Ground`, `ScoreZone`), Layer, Build Settings, dan Player Settings Android sudah diatur
> - APK siap pasang: `Builds/FlappyBird.apk` (ARM64, IL2CPP, min Android 7.0 / API 24)
> - Script generator: `Assets/Editor/FlappyAutoSetup.cs` (menu **Flappy Bird → Auto Setup Project**; jalankan hanya jika ingin reset/membangun ulang scene & prefab)
>
> Langkah manual di bawah tetap disediakan sebagai dokumentasi/referensi bila ingin
> menyusun atau mengubah scene sendiri. Untuk langsung mencoba: buka proyek di Unity,
> buka `Assets/Scene/splash.unity`, tekan **Play**, atau pasang `Builds/FlappyBird.apk`
> ke perangkat Android.

Panduan ini menjelaskan langkah demi langkah menyusun scene, prefab, UI, animasi,
audio, sampai build APK Android dari script yang sudah ada di `Assets/Script/`.

Semua angka posisi/skala di bawah adalah nilai acuan untuk **kamera Orthographic
size 5, orientasi Portrait 9:16** (layar dunia vertikal −5 s/d +5, horizontal
kiri/kanan ±2,8). Silakan sesuaikan sedikit bila memakai aset/ukuran lain, yang
penting adalah nilai referensi di Inspector saling konsisten.

---

## 0. Struktur Folder Akhir

```
Assets/
├── Animasi/            → BirdFlap.controller + BirdFlap.anim
├── Font/               → flappy bird.TTF
├── Gambar/             → sprite: bird, pipes, ground, background, UI, dll.
├── Prefab/             → PipePair.prefab, GroundTile.prefab (opsional)
├── Scene/              → splash.unity, play.unity
├── Script/             → SplashManager.cs, BirdController.cs, PipeSpawner.cs,
│                          PipeMover.cs, GroundLooper.cs, GameManager.cs,
│                          AudioManager.cs
└── Suara/              → sfx_wing.mp3, score.mp3, sfx_hit.mp3, dll.
```

> Catatan: file `Assets/bird.png` di root `Assets/` adalah duplikat dari
> `Assets/Gambar/bird.png`; boleh diabaikan atau dihapus.

### Jika folder `Assets` ini belum berada di dalam proyek Unity

1. Buat proyek baru di Unity Hub: template **2D (Core)** (Unity 2022.3 LTS atau Unity 6).
2. Tutup Unity, lalu salin seluruh isi folder `Assets/` ini ke folder `Assets/`
   proyek baru (gabungkan/merge).
3. Buka kembali proyek.

### Pengaturan Import Aset

Pilih semua sprite di `Assets/Gambar/`, lalu di Inspector:

| Properti | Nilai |
|---|---|
| Texture Type | Sprite (2D and UI) |
| Sprite Mode | Single (kecuali `pipes.png` dan `bird.png` → Multiple) |
| Pixels Per Unit | 100 |
| Filter Mode | Point (no filter) |
| Compression | None |
| Generate Physics Shape | ✔ (untuk ground/pipa) |

Tekan **Apply**.

**Slice `pipes.png` (108×320) → 2 sprite pipa:**
1. Pilih `pipes.png`, set Sprite Mode = **Multiple**, klik **Sprite Editor** → **Slice**.
2. Slice Type = **Grid By Cell Size**, Pixel Size = **52 × 320**, Offset 0, Padding 0 → Apply.
3. Akan ada 2 potongan: kiri (0–51) = pipa dengan bibir di bawah → beri nama
   **`pipe_atas`**; kanan (56–107) = pipa dengan bibir di atas → beri nama
   **`pipe_bawah`**. (Biarkan kolom transparan 52–55, tidak perlu di-slice.)
4. Apply.

**Slice `bird.png` (102×24) → 3 frame animasi (opsional untuk animasi):**
1. Sprite Mode = **Multiple** → Sprite Editor → Slice → Grid By Cell Size
   **34 × 24** → Apply. Beri nama **`bird_1`**, **`bird_2`**, **`bird_3`**.
2. Jika tidak ingin repot animasi, bisa juga pakai salah satu frame sebagai
   sprite biasa (Sprite Mode Single).

**Font:** `Assets/Font/flappy bird.TTF` langsung bisa dipilih pada komponen UI
**Text** (Font = `flappy bird`). `flappyfont.png` tidak wajib dipakai.

**Audio:** biarkan default (Load Type: Decompress On Load sudah cukup untuk SFX pendek).

---

## 1. Tags & Layers

Buka **Edit → Project Settings → Tags and Layers**.

### Tags (tab Tags)

| Tag | Dipakai oleh |
|---|---|
| `Pipe` | anak `TopPipe` dan `BottomPipe` pada prefab `PipePair` |
| `Ground` | objek `GroundA` dan `GroundB` |
| `ScoreZone` | anak `ScoreZone` (trigger skor) pada prefab `PipePair` |

> Tag harus dibuat **sebelum** memilihnya di Inspector. Tanpa tag ini,
> `CompareTag` di script akan melempar error *"Tag: Pipe is not defined"*.

### Layers

| Layer | Gunakan untuk |
|---|---|
| `Pipe` (misal User Layer 8) | `TopPipe`, `BottomPipe` |
| `Ground` (misal User Layer 9) | `GroundA`, `GroundB` |
| `ScoreZone` (misal User Layer 10) | `ScoreZone` |

(Layer bersifat opsional untuk gameplay karena script memakai Tag; tapi
disarankan agar rapi dan memudahkan pengaturan **Physics 2D**.)

### Physics 2D Matrix (opsional)

**Project Settings → Physics 2D**:
- Pastikan `Bird` (Default) vs `Pipe`, `Ground`, `ScoreZone` tetap tercentang.
- `ScoreZone` vs `Pipe` dan `ScoreZone` vs `Ground` boleh di-uncheck
  (tidak dibutuhkan, trigger tidak memberi respons fisika).

---

## 2. Animasi Burung (Folder `Assets/Animasi/`)

1. Buat folder `Assets/Animasi/`.
2. Klik kanan di folder `Animasi` → **Create → Animation** → beri nama
   `BirdFlap.anim`.
3. Dengan `Bird` yang punya `SpriteRenderer` terpilih, buka **Window → Animation →
   Animation** lalu buat clip kedua `BirdIdle.anim` (opsional) atau cukup satu clip:
   - **Clip `BirdFlap`**: tambahkan properti `Sprite Renderer → Sprite`, buat
     3 keyframe pada frame 0, 2, 4 berisi `bird_1`, `bird_2`, `bird_3`, lalu
     keyframe frame 6 = `bird_1`. Set **Sample Rate = 12** dan centang **Loop Time**.
4. Buat **Animator Controller** di folder `Animasi`:
   **Create → Animator Controller** → nama `BirdFlap.controller`.
5. Dobel-klik controller, lalu di tab Animator:
   - Buat state **`Idle`** (default) dengan Motion = `bird_1` (atau kosongkan jika
     hanya pakai 1 sprite).
   - Buat state **`Flap`** dengan Motion = `BirdFlap.anim`.
   - Klik state `Flap` → **Make Transition** ke `Idle` (Has Exit Time ✔, Exit Time 1).
   - Dari **Parameters**: tambahkan parameter **Trigger** bernama **`Flap`**.
   - Klik kanan state `Idle` → **Make Transition** ke `Flap`: matikan Has Exit Time,
     tambahkan Condition `Flap`. Lakukan hal yang sama dari `Any State` → `Flap`
     (Condition `Flap`, Has Exit Time ✘) agar setiap flap memicu ulang animasi.
6. Nanti `Animator` pada objek `Bird` di scene `play` diisi controller ini dan
   field `Bird Animator` pada `BirdController` diisi komponen Animator tersebut.

> Jika tidak membuat animasi, kosongkan saja field `birdAnimator` — script aman
> terhadap referensi null.

---

## 3. Scene `splash`

Buat scene baru: **File → New Scene** → simpan ke
`Assets/Scene/splash.unity`.

### Hierarki yang diinginkan

```
splash (scene)
├── Main Camera          (Orthographic, size 5, warna Background bebas)
├── SplashCanvas         (Canvas: Screen Space - Overlay + Canvas Scaler)
│   └── SplashGroup      (RectTransform full-stretch + CanvasGroup.alpha = 0)
│       ├── DeveloperLogo (Image: Gambar/Logo.png, Preserve Aspect ✔)
│       └── GameLogo      (Image: Gambar/title.png, Preserve Aspect ✔)
├── EventSystem
└── SplashManager        (Script SplashManager)
```

### Langkah

1. **Canvas**: GameObject → UI → Canvas. Nama `SplashCanvas`.
   - Canvas Scaler: UI Scale Mode = **Scale With Screen Size**,
     Reference Resolution **1080 × 1920**, Match = **0.5**.
2. Anak `SplashGroup`: GameObject → UI → Panel (atau Empty UI), beri nama
   `SplashGroup`. Pada Rect Transform klik anchor preset **stretch-stretch**
   (kiri-atas kanan-bawah 0 semua), lalu **Add Component → Canvas Group**
   (`Alpha = 0`).
3. Anak `DeveloperLogo`: UI → Image, sprite = `Gambar/Logo.png` (logo developer),
   centang **Preserve Aspect**.
   - Rect Transform: Anchor = center, Pos X 0, Pos Y +250, Width 700, Height 160.
4. Anak `GameLogo`: UI → Image, sprite = `Gambar/title.png` (logo "Flappy Bird"),
   Preserve Aspect ✔.
   - Rect Transform: Anchor = center, Pos X 0, Pos Y −150, Width 700, Height 190.
5. Buat GameObject kosong `SplashManager` → **Add Component → SplashManager**.
   Isi di Inspector:
   | Field | Nilai |
   |---|---|
   | Canvas Group | `SplashGroup` |
   | Display Duration | `2.2` |
   | Fade Duration | `0.4` |
   | Target Scene | `play` |

   Total waktu tampil ≈ 0,4 + 2,2 + 0,4 = **3,0 detik**, lalu otomatis
   `SceneManager.LoadScene("play")`.
6. **File → Save** (Ctrl+S) ke `Assets/Scene/splash.unity`.

---

## 4. Scene `play`

Buat scene baru lagi → simpan ke `Assets/Scene/play.unity`.

### Hierarki yang diinginkan

```
play (scene)
├── Main Camera              (Orthographic, size 5, pos (0,0,-10))
├── BackgroundA              (SpriteRenderer background.png, order -10)
├── BackgroundB              (salinan BackgroundA, di kanan)
├── GroundA                  (SpriteRenderer ground.png, order 10, BoxCollider2D, Tag & Layer Ground)
├── GroundB                  (salinan GroundA, di kanan)
├── PipeSpawner              (Script PipeSpawner)
├── Bird                     (SpriteRenderer, Rigidbody2D, CircleCollider2D, Animator, BirdController)
├── EventSystem
├── GameCanvas               (Canvas + CanvasScaler + GraphicRaycaster)
│   ├── ScoreText            (Legacy Text)
│   ├── ReadyPanel           (Empty UI, full-stretch)
│   │   ├── GetReadyImage    (Image get-ready.png)
│   │   └── InstructionsImage(Image instructions.png)
│   └── GameOverPanel        (Empty UI + Image hitam alpha 0.4, full-stretch)
│       ├── GameOverTitle    (Image gameover.png)
│       ├── ScoreboardImage  (Image scoreboard.png)
│       ├── FinalScoreText   (Legacy Text)
│       ├── BestScoreText    (Legacy Text)
│       └── PlayAgainButton  (Button + Image start-button.png)
├── GameManager              (Script GameManager)
└── AudioManager             (AudioSource + Script AudioManager)
```

### 4.1 Kamera

- Pilih `Main Camera`: Projection **Orthographic**, Size **5**, Position (0, 0, −10),
  Clear Flags Solid Color, Background bebas (misal biru langit `#4EC0CA`).

### 4.2 Background & Ground (Infinite Scrolling)

1. **BackgroundA**: buat Empty bernama `BackgroundA` di (0, 0, 0). Sebagai anak,
   buat SpriteRenderer (GameObject → 2D Object → Sprites → Square, lalu ganti
   Sprite = `Gambar/background.png`). Beri nama anak/objek `BackgroundA` dengan
   Scale **(2, 2, 1)** → ukuran dunia 5,76 × 10,1. Sorting Order **−10**.
2. Duplikat `BackgroundA` (Ctrl+D) → nama `BackgroundB`, ubah Position X = **+5,76**.
3. **GroundA**: SpriteRenderer `Gambar/ground.png`, Scale **(1.8, 1.8, 1)**
   → ukuran dunia **6,03 × 2,016**. Position **(0, −3.99, 0)**, Sorting Order **10**.
   - **Add Component → Box Collider 2D** (auto-fit sprite).
   - Tag = **Ground**, Layer = **Ground**.
4. Duplikat `GroundA` → nama `GroundB`, Position X = **+6,03**.
5. Buat Empty `GroundLooper` di (0,0,0) → **Add Component → GroundLooper**:
   | Field | Nilai |
   |---|---|
   | Ground A | `GroundA` |
   | Ground B | `GroundB` |
   | Ground Speed | `2.5` |
   | Ground Tile Width | `6.03` (harus = lebar 1 tile ground) |
   | Background A | `BackgroundA` |
   | Background B | `BackgroundB` |
   | Background Speed | `0.4` |
   | Background Tile Width | `5.76` |

   Cara kerja: kedua tile bergerak ke kiri; saat sebuah tile mencapai
   `x ≤ −tileWidth`, tile itu digeser ke kanan sebesar `2 × tileWidth` sehingga
   tampak menyambung tanpa putus.

### 4.3 Burung (`BirdController`)

1. Buat Empty `Bird` di **(0, 1.5, 0)**, Scale **(1.5, 1.5, 1)**.
2. Tambahkan komponen:
   - **Sprite Renderer**: Sprite = `bird_1` (atau `bird.png`), Sorting Order **5**.
   - **Animator**: Controller = `Assets/Animasi/BirdFlap.controller`.
   - **Rigidbody 2D**:
     | Properti | Nilai |
     |---|---|
     | Body Type | Dynamic |
     | Gravity Scale | `2` |
     | Constraints | Freeze Rotation **Z** ✔ |
     | Collision Detection | Continuous |
     | Interpolate | Interpolate |
   - **Circle Collider 2D**: Radius **0.14** (dalam local space; × scale 1.5 = ±0,21 dunia).
   - **Script `BirdController`**:
     | Field | Nilai |
     |---|---|
     | Flap Force | `5.5` |
     | Gravity Scale | `2` |
     | Max Fall Speed | `-9` |
     | Tilt Up Angle | `25` |
     | Tilt Down Angle | `-75` |
     | Tilt Smooth | `8` |
     | Tap Cooldown | `0.08` |
     | Bird Animator | komponen Animator pada `Bird` |

   > Script akan mengatur `constraints`, `gravityScale`, dan mode tumbukan
   > otomatis di `Awake`, jadi nilai di Inspector adalah nilai awal.
   > `Gravity Scale` pada Rigidbody2D dan field `Gravity Scale` di script
   > sebaiknya sama.

### 4.4 Prefab Pipa (`Assets/Prefab/PipePair.prefab`)

1. Di scene `play` (area kosong), buat Empty bernama **`PipePair`** di (0, 0, 0).
   **Add Component → PipeMover** (biarkan dulu referensinya kosong).
2. Anak pertama: Empty bernama **`TopPipe`**:
   - Add **Sprite Renderer**, Sprite = `pipe_atas` (hasil slice kiri `pipes.png`),
     Sorting Order **0**.
   - Scale **(1.5, 1.5, 1)** → ukuran dunia **0,78 × 4,8**.
   - Add **Box Collider 2D** (auto-fit).
   - Tag = **Pipe**, Layer = **Pipe**.
   - Position sementara: (0, 3.5, 0).
3. Duplikat `TopPipe` → nama **`BottomPipe`**:
   - Sprite = `pipe_bawah` (hasil slice kanan `pipes.png`).
   - Position sementara: (0, −3.5, 0).
   - Tag tetap **Pipe**, Layer **Pipe**.
4. Anak ketiga: Empty bernama **`ScoreZone`** di (0, 0, 0):
   - Add **Box Collider 2D**: **Is Trigger ✔**, Size = X **0.6**, Y **1.76**, Offset (0,0).
   - Tag = **ScoreZone**, Layer = **ScoreZone**.
5. Pilih root `PipePair` → isi komponen `PipeMover`:
   | Field | Nilai |
   |---|---|
   | Top Pipe | `TopPipe` (Transform) |
   | Bottom Pipe | `BottomPipe` (Transform) |
   | Score Zone | komponen BoxCollider2D pada `ScoreZone` |
   | Move Speed | `2.5` |
   | Destroy X | `-4` |
   | Gap Size | `2.2` |
   | Fallback Pipe Length | `4.8` |

   Cara kerja: saat di-spawn, `PipeMover.Configure(centerY)` menempatkan
   `TopPipe` di atas celah, `BottomPipe` di bawah celah, dan `ScoreZone` tepat di
   tengah celah (ukuran trigger otomatis disesuaikan dengan `gapSize`).

6. Seret root `PipePair` dari Hierarchy ke folder `Assets/Prefab/` untuk membuat
   prefab. Setelah prefab terbentuk, hapus `PipePair` dari scene `play`
   (prefab tetap tersimpan).

### 4.5 Pipe Spawner

Buat Empty `PipeSpawner` di (0, 0, 0) → **Add Component → PipeSpawner**:

| Field | Nilai |
|---|---|
| Pipe Prefab | `Assets/Prefab/PipePair.prefab` |
| Spawn X | `4` |
| Spawn Interval | `1.6` |
| First Spawn Delay | `0.6` |
| Gap Size | `2.2` (harus sama dengan `PipeMover.Gap Size`) |
| Min Center Y | `-0.8` |
| Max Center Y | `2.0` |

- Pipa hanya muncul & bergerak saat state **Playing** (setelah tap pertama) dan
  berhenti saat **Game Over**.
- Pipa dihancurkan otomatis saat `x < -4` (`Destroy`).

### 4.6 UI Canvas & `GameManager`

1. Buat **Canvas** (GameObject → UI → Canvas), nama `GameCanvas`.
   - Render Mode: Screen Space - Overlay.
   - Canvas Scaler: Scale With Screen Size, Reference Resolution **1080 × 1920**,
     Match **0.5**.
   - Pastikan ada **Graphic Raycaster** (otomatis) dan **EventSystem** di scene
     (otomatis dibuat saat Canvas pertama dibuat).
2. **`ScoreText`** (anak Canvas): GameObject → UI → **Legacy → Text**, nama `ScoreText`.
   - Text = `0`, Font = `flappy bird` (TTF), Font Size **90**, Alignment center,
     Color putih, **Best Fit ✔** (Min 30, Max 110).
   - Rect Transform: Anchor = Top Center (anchor min/max X 0.5, Y 1),
     Pos X 0, Pos Y **−140**, Width 400, Height 160.
   - Opsional: Add Component **Shadow** agar terbaca di background terang.
3. **`ReadyPanel`** (anak Canvas): GameObject → UI → Panel, nama `ReadyPanel`,
   hilangkan komponen Image (atau set Alpha 0), Rect Transform stretch full.
   Anak:
   - `GetReadyImage`: UI → Image, sprite `Gambar/get-ready.png`, Preserve Aspect ✔,
     Anchor center, Pos (0, 220), Width 620, Height 175.
   - `InstructionsImage`: UI → Image, sprite `Gambar/instructions.png`,
     Preserve Aspect ✔, Anchor center, Pos (0, −60), Width 300, Height 260.
4. **`GameOverPanel`** (anak Canvas): GameObject → UI → Panel, nama `GameOverPanel`,
   Image = sprite default (putih), Color hitam dengan **Alpha 120** (semi-transparan),
   Rect Transform stretch full. **Nonaktifkan** GameObject-nya di scene (script
   akan mengaktifkan saat Game Over). Anak:
   - `GameOverTitle`: Image `Gambar/gameover.png`, Preserve Aspect ✔,
     Anchor center, Pos (0, 430), Width 620, Height 145.
   - `ScoreboardImage`: Image `Gambar/scoreboard.png`, Preserve Aspect ✔,
     Anchor center, Pos (0, 40), Width 660, Height 335.
   - `FinalScoreText`: Legacy Text, teks `0`, font `flappy bird`, Font Size 70,
     Alignment center (Middle Center), Color putih. Anchor center,
     Pos **(150, 95)**, Width 220, Height 90.
   - `BestScoreText`: Legacy Text, teks `0`, font `flappy bird`, Font Size 70,
     Alignment center, Color putih. Anchor center, Pos **(150, −75)**,
     Width 220, Height 90.
   - `PlayAgainButton`: GameObject → UI → **Button** (bukan *Button - TextMeshPro*),
     nama `PlayAgainButton`. Hapus anak teks bawaannya bila tidak perlu.
     - Image komponen Button = `Gambar/start-button.png` (Image Type Simple,
       Preserve Aspect opsional), Anchor center, Pos (0, −330),
       Width 320, Height 180.
     - Hapus/ubah teks anaknya jika tidak diperlukan.
     - Pada komponen **Button → On Click ()**: klik **+**, seret GameObject
       `GameManager` ke slot objek, pilih fungsi **GameManager → RestartGame()**.
5. Buat Empty `GameManager` di (0,0,0) → **Add Component → GameManager**:

| Field | Nilai |
|---|---|
| Score Text | `ScoreText` (komponen Text) |
| Ready Panel | `ReadyPanel` |
| Game Over Panel | `GameOverPanel` |
| Final Score Text | `FinalScoreText` (komponen Text) |
| Best Score Text | `BestScoreText` (komponen Text) |
| Play Scene Name | `play` |
| High Score Key | `FlappyBird.HighScore` |

> `GameManager` memakai `PlayerPrefs` untuk menyimpan High Score dan
> `SceneManager.LoadScene("play")` untuk tombol Play Again.

### 4.7 Audio Manager

1. Buat Empty `AudioManager` di (0,0,0).
2. **Add Component → Audio Source** → uncheck **Play On Awake**, Loop ✘,
   Spatial Blend **0 (2D)**.
3. **Add Component → AudioManager**:
   | Field | Clip yang disarankan |
   |---|---|
   | Wing Clip | `Suara/sfx_wing.mp3` (atau `flap.mp3`) |
   | Point Clip | `Suara/score.mp3` |
   | Hit Clip | `Suara/sfx_hit.mp3` (atau `pipe-hit.mp3`) |
   | Sfx Volume | `1` |

### 4.8 Simpan

Tekan **Ctrl+S** untuk menyimpan `Assets/Scene/play.unity`.

---

## 5. Ringkasan Alur Script

1. `SplashManager` (scene `splash`) → fade in/out logo → `SceneManager.LoadScene("play")`.
2. Scene `play` dimuat → `GameManager` state **Ready** → `BirdController` menonaktifkan
   fisika burung, UI `ReadyPanel` tampil, ground/background bergerak.
3. Tap pertama (layar sentuh `TouchPhase.Began`, klik mouse, atau Space) →
   `GameManager.HandlePlayerTap()` → state **Playing** → `BirdController.Flap()`
   memberi `velocity.y = flapForce`, memicu trigger animasi `Flap` & SFX wing.
4. `PipeSpawner` mulai memunculkan `PipePair` tiap `spawnInterval` dengan Y acak;
   `PipeMover` menggerakkan pipa ke kiri lalu `Destroy` saat keluar layar.
5. Burung melewati `ScoreZone` → `OnTriggerEnter2D` → `GameManager.AddScore()`
   (skor +1, SFX point, trigger dinonaktifkan agar tidak dihitung dua kali).
6. Burung menabrak objek ber-Tag `Pipe`/`Ground` → `OnCollisionEnter2D` →
   `GameManager.GameOver()` → state **GameOver**, pipa & ground berhenti, burung
   membeku, SFX hit, High Score disimpan ke `PlayerPrefs`, `GameOverPanel` tampil.
7. Tombol Play Again → `GameManager.RestartGame()` → reload scene `play`.

---

## 6. Uji Coba di Unity Editor

1. Buka `splash.unity` → tekan **Play**: logo memudar masuk, tampil ±2,2 detik,
   memudar keluar, lalu pindah otomatis ke `play`.
2. Di `play`:
   - Tekan **Space** / klik kiri → burung flap, `ReadyPanel` hilang, pipa mulai muncul.
   - Pastikan skor bertambah saat melewati celah dan Game Over muncul saat menabrak.
   - Klik **Play Again** → skor reset ke 0, High Score tetap tersimpan
     (cek dengan `Edit → Clear All PlayerPrefs` untuk reset High Score saat testing).
3. Cek Console tidak ada error merah.

---

## 7. Build Settings & Konfigurasi Android

### 7.1 Daftarkan Scene

**File → Build Settings** (Ctrl+Shift+B):

1. Klik **Add Open Scenes** untuk `splash.unity`, atau seret manual file scene
   dari `Assets/Scene/` ke daftar **Scenes In Build**.
2. Atur urutan sehingga:
   - Index **0**: `Assets/Scene/splash` (✔ tercentang)
   - Index **1**: `Assets/Scene/play` (✔ tercentang)

### 7.2 Switch Platform ke Android

1. Pastikan modul **Android Build Support** sudah terpasang di Unity Hub
   (lihat 7.4).
2. Di jendela Build Settings, pilih **Android** di daftar platform, klik
   **Switch Platform**. Tunggu reimport selesai.
3. Pastikan pilihan **Build System**:
   - **Gradle** (default) untuk build APK / AAB.
   - **Export Project** hanya bila ingin build lewat Android Studio.
4. Klik **Player Settings...** (tombol di kiri bawah Build Settings).

### 7.3 Player Settings (Android)

**Player → Company and Product:**
| Field | Contoh |
|---|---|
| Company Name | `NamaDeveloper` |
| Product Name | `Flappy Bird` |
| Package Name (Identification) | `com.namadev.flappybird` (harus unik, huruf kecil) |
| Version | `1.0` (Bundle Version Code `1`) |

**Player → Resolution and Presentation → Resolution:**
| Field | Nilai |
|---|---|
| Default Orientation | **Portrait** |
| Auto Rotation | hanya centang **Portrait** (matikan landscape/portrait upside down) |
| Render outside safe area | opsional ✔ |

**Player → Other Settings:**
| Field | Nilai |
|---|---|
| Scripting Backend | **IL2CPP** |
| Target Architectures | **ARM64** ✔ (ARMv7 opsional untuk perangkat lama) |
| Minimum API Level | **Android 7.0 (API 24)** atau sesuai kebutuhan |
| Target API Level | Automatic (highest installed) |
| Graphics APIs | default (Vulkan/OpenGLES3) |
| Managed Stripping Level | Disabled/Minimal untuk menghindari masalah refleksi |
| Active Input Handling | Input Manager (Old) — karena script memakai `UnityEngine.Input` |

**Player → Splash Image:** boleh dibiarkan default (logo Unity) atau diatur
sesuai kebutuhan; splash scene buatan sendiri tetap tampil setelah splash Unity.

**Player → Publishing Settings:**
- Biarkan **Custom Keystore** kosong untuk testing APK (otomatis memakai debug keystore).
- Untuk rilis ke Play Store, buat keystore baru (Keystore Manager → Create New)
  dan centang Custom Keystore.

### 7.4 Cek Android SDK, NDK, dan JDK

1. Buka **Unity Hub → Installs**, klik ikon gerigi pada versi Unity yang dipakai →
   **Add Modules**, pastikan terpasang:
   - **Android Build Support**
   - **Android SDK & NDK Tools**
   - **OpenJDK**
2. Di Unity Editor: **Edit → Preferences → External Tools** (Windows: Edit → Preferences).
   Pada bagian **Android**:
   - Android SDK, OpenJDK, NDK → pilih opsi
     **Installed with Unity (recommended)** (atau arahkan manual ke folder modul).
   - Lokasi bawaan (Windows):
     `C:\Program Files\Unity\Hub\Editor\<versi>\Editor\Data\PlaybackEngines\AndroidPlayer\SDK`
     (begitu juga folder `OpenJDK` dan `NDK`).
   - Pastikan path tidak merah/error. Jika merah, modul belum terpasang lengkap —
     ulangi langkah 1.
3. Pastikan tidak ada karakter/ruang aneh pada path proyek jika Gradle gagal
   (disarankan proyek di path sederhana, misal `C:\Projects\FlappyBird`).
4. Cek perangkat Android:
   - Aktifkan **Opsi Pengembang → USB Debugging**.
   - Sambungkan via USB, set mode **File Transfer / MTP**, izinkan debugging (RSA).
   - Perangkat akan muncul di dropdown **Run Device** pada Build Settings.

### 7.5 Build APK

1. Di **Build Settings**, pastikan Scene list benar dan platform **Android** aktif.
2. Klik **Build** (atau **Build And Run** untuk langsung pasang ke perangkat):
   - Untuk APK: matikan **Build App Bundle (Google Play)**, simpan misal sebagai
     `FlappyBird.apk`.
   - Untuk Play Store: centang **Build App Bundle (Google Play)** → `.aab`.
3. Tunggu proses compile + Gradle. Jika sukses, APK bisa diinstal langsung ke
   perangkat (drag & drop / `adb install FlappyBird.apk`) atau dijalankan lewat
   **Build And Run**.
4. Uji di perangkat: tap untuk flap, pastikan suara, skor, High Score, dan tombol
   Play Again bekerja, serta orientasi terkunci Portrait.

---

## 8. Troubleshooting

| Gejala | Penyebab & Solusi |
|---|---|
| `Tag: Pipe is not defined` | Tag `Pipe`/`Ground`/`ScoreZone` belum dibuat di Project Settings → Tags and Layers, atau salah penulisan huruf besar/kecil. |
| Burung tidak flap saat tap/klik | Pastikan `GameManager` ada di scene, `Bird` memiliki `Rigidbody2D` + `CircleCollider2D`, dan tidak ada error di Console. |
| Burung jatuh/miring saat Ready | `BirdController` di `Start` menonaktifkan fisika; pastikan script terpasang di `Bird` dan `BirdController` tidak di-disable. |
| Skor tidak bertambah | Cek `ScoreZone` memiliki **BoxCollider2D Is Trigger ✔**, Tag **ScoreZone**, dan berada di antara pipa (lihat Scene view saat Play). Pastikan `PipeMover.ScoreZone` terisi. |
| Skor bertambah dobel | Trigger sudah dinonaktifkan script saat kena pertama kali; pastikan hanya ada satu `ScoreZone` per prefab. |
| Pipa tidak muncul | `PipeSpawner.PipePrefab` belum diisi, atau `PipeSpawner` tidak berada di scene `play`, atau game belum state Playing (belum tap pertama). |
| Pipa muncul tapi tidak bergerak | `PipeMover.MoveSpeed` = 0 atau state belum Playing; cek juga `PipeMover` ada di root prefab dan referensi `TopPipe`/`BottomPipe` terisi. |
| Pipa terlihat putus / tidak menutup layar | Sesuaikan `Min Center Y`/`Max Center Y` atau skala panjang pipa; pastikan `Gap Size` di `PipeSpawner` sama dengan `PipeMover`. |
| Ground tidak menyambung | `Ground Tile Width` harus sama dengan lebar satu tile setelah diskalakan, dan jarak `GroundA`–`GroundB` = nilai tersebut. |
| Tombol Play Again tidak merespons | Pastikan ada `EventSystem` di scene, `Canvas` memiliki `Graphic Raycaster`, dan tombol `On Click` sudah menunjuk ke `GameManager.RestartGame()`. |
| `Text` tidak ditemukan di menu UI | Unity versi baru: gunakan GameObject → UI → **Legacy → Text**. Script memakai `UnityEngine.UI.Text`. |
| Error build Android terkait SDK/JDK | Pasang modul Android SDK & NDK Tools + OpenJDK di Unity Hub, lalu pilih ulang path di Preferences → External Tools. |
| APK tidak bisa diinstal di perangkat | Pastikan ARM64 (atau ARMv7) sesuai arsitektur perangkat, dan Package Name unik. |
| Compile error `velocity` di Unity 6 | Script sudah memakai `#if UNITY_6000_0_OR_NEWER` dengan `linearVelocity`, jadi aman di Unity versi lama maupun Unity 6+. |
