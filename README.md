# volleyball-unity

Game voli Unity untuk Android. APK di-build otomatis lewat GitHub Actions, tanpa buka Unity Editor.

## Cara kerja

- Project Unity ada di root repo (`Assets/`, `Packages/`, `ProjectSettings/`).
- Tiap push ke `main` (atau klik **Run workflow**), GitHub Actions build APK pakai [GameCI](https://game.ci).
- Hasil: artifact `volleyball-apk` di halaman run Actions (file `.apk`, bisa diunduh dari HP).
- Setting Android (package `com.zcxubs.volleyball`, IL2CPP, ARM64, landscape) ada di `Assets/Editor/BuildScript.cs`.
- Kalau belum ada scene, build script bikin `Assets/Scenes/Main.unity` kosong otomatis.

## Setup sekali saja: lisensi Unity (WAJIB)

Unity butuh lisensi buat build di CI. Pakai akun Unity Personal (gratis).

1. Tab **Actions** -> workflow **Aktivasi Lisensi Unity** -> **Run workflow**.
2. Setelah selesai, unduh artifact `Manual Activation File` (file `.alf`).
3. Buka https://license.unity3d.com/manual , upload `.alf`, pilih Unity Personal, unduh file `.ulf`.
4. Di repo: **Settings -> Secrets and variables -> Actions -> New repository secret**, isi:
   - `UNITY_LICENSE` = seluruh isi file `.ulf`
   - `UNITY_EMAIL` = email akun Unity
   - `UNITY_PASSWORD` = password akun Unity
5. Jalankan workflow **Build APK**.

## Struktur

```
.github/workflows/build-apk.yml         build APK
.github/workflows/activate-license.yml  bikin file aktivasi lisensi
Assets/Editor/BuildScript.cs            setting + entry build Android
Assets/Scripts/                         script game (nanti)
Packages/manifest.json                  package Unity
ProjectSettings/ProjectVersion.txt      versi Unity (2022.3.21f1)
```

## Catatan

- APK ditandatangani debug key (cukup buat install langsung). Rilis Play Store butuh keystore sendiri.
- Build pertama lama (download image Unity, sekitar 10-20 menit); berikutnya lebih cepat berkat cache `Library`.
