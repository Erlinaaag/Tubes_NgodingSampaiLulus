# Tubes_Ngoding-Sampai-Lulus

Tugas Besar Strategi Algoritma  
Implementasi Algoritma Greedy pada Bot Robocode Tank Royale menggunakan C# (.NET)

## Deskripsi Proyek

Proyek ini merupakan implementasi algoritma greedy pada permainan **Robocode Tank Royale**. Tujuan utama dari bot yang dibuat adalah memperoleh skor setinggi mungkin pada akhir pertandingan dengan memilih tindakan terbaik pada setiap kondisi permainan secara lokal (*local optimum*).

Pada proyek ini dibuat 4 bot dengan heuristic greedy yang berbeda, yaitu:

- GreatWall
- GreedyGodBot
- MyBot2 (Bot Utama)
- DamageDealerBot

---

## Penjelasan Singkat Algoritma Greedy Setiap Bot

### 1. GreatWall — Defensive Survival Heuristic

GreatWall menerapkan strategi greedy defensif yang berfokus pada kemampuan bertahan hidup (*survival*). Bot bergerak mengikuti dinding arena untuk meminimalkan arah serangan lawan. Pemilihan kekuatan peluru dilakukan berdasarkan jarak musuh:

- Jarak dekat → power besar
- Jarak menengah → power sedang
- Jarak jauh → power kecil

Bot juga akan mengubah arah ketika terkena peluru atau musuh terlalu dekat.

---

### 2. GreedyGodBot — Adaptive Hybrid Heuristic

GreedyGodBot menggunakan strategi greedy adaptif yang mengombinasikan penyerangan dan pertahanan. Bot menerapkan:

- Predictive targeting
- Adaptive fire power
- Strafing movement
- Anti-wall movement

Bot memilih tindakan yang memberikan keuntungan terbesar berdasarkan kondisi pertandingan saat itu.

---

### 3. MyBot2 — Accuracy-Based Heuristic (Bot Utama)

MyBot2 merupakan bot utama yang menggunakan strategi greedy berbasis akurasi tembakan. Bot menerapkan:

- Radar lock
- Gun lock
- Predictive aiming
- Adaptive fire power

Bot hanya menembak ketika arah turret telah cukup akurat sehingga mengurangi pemborosan energi akibat peluru meleset.

---

### 4. DamageDealerBot — Aggressive Damage Heuristic

DamageDealerBot berfokus pada menghasilkan *damage* sebesar mungkin terhadap lawan. Strategi yang digunakan meliputi:

- Hard radar lock
- Predictive aiming
- Orbit movement
- Adaptive fire power

Bot memprioritaskan tindakan yang menghasilkan *damage* maksimum pada setiap kondisi permainan.

---

## Requirement Program

Sebelum menjalankan program, pastikan perangkat telah menginstal:

### Software yang dibutuhkan

1. .NET SDK 10.0
   Download:
   https://dotnet.microsoft.com/

2. Robocode Tank Royale
   Download:
   https://robocode-dev.github.io/tank-royale/

3. IDE (Opsional)
   - Visual Studio 2022+
   - Visual Studio Code
   - JetBrains Rider

4. Git
   Download:
   https://git-scm.com/

---

## Struktur Repository

```text
Tubes_Ngoding-Sampai-Lulus
│── src/
│   ├── main-bot/
│   │   └── MyBot2/
│   │
│   └── alternative-bots/
│       ├── GreatWall/
│       ├── GreedyGodBot/
│       └── DamageDealerBot/
│
├── doc/
│   └── laporan.pdf
│
└── README.md
```

---

## Cara Menjalankan Program

### 1. Clone Repository

```bash
git clone https://github.com/username/Tubes_Ngoding-Sampai-Lulus.git
```

Masuk ke folder project:

```bash
cd Tubes_Ngoding-Sampai-Lulus
```

---

### 2. Build Bot

Masuk ke folder bot yang ingin dijalankan, contoh MyBot2:

```bash
cd src/main-bot/MyBot2
```

Build project:

```bash
dotnet build
```

Jika berhasil akan muncul:

```text
Build succeeded.
```

---

### 3. Run Bot

Jalankan bot menggunakan command:

```bash
dotnet run
```

Lakukan langkah yang sama untuk bot lainnya pada folder masing-masing.

---

## Bot Utama

Bot utama yang digunakan pada kompetisi adalah:

MyBot2

Dengan heuristic:

Accuracy-Based Heuristic

---

## Author

Kelompok: Ngoding Sampai Lulus

Anggota:

1. Erlin Agesti Risadi — 124140009  
2. Bela Citra Permata Sari — 124140051  
3. Ribka Deuina Manik — 124140014

---

## Version

Release pertama:

v1.0
