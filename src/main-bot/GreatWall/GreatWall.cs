using System;
using System.Drawing;
using Robocode.TankRoyale.BotApi;
using Robocode.TankRoyale.BotApi.Events;

public class GreatWall : Bot
{
    // Jarak gerak utama
    double moveAmount;

    // Arah gerak di dinding
    int wallDirection = 1;

    // Status aman
    bool safeMode = true;

    static void Main()
    {
        new GreatWall().Start();
    }

    public GreatWall() : base(BotInfo.FromFile("GreatWall.json"))
    {
    }

    public override void Run()
    {
        // Warna bot
        BodyColor = Color.Gold;
        TurretColor = Color.Black;
        RadarColor = Color.Red;
        BulletColor = Color.Yellow;
        ScanColor = Color.Yellow;

        // Mengambil ukuran arena terbesar
        moveAmount = Math.Max(ArenaWidth, ArenaHeight);

        // Pergi menempel ke dinding
        TurnRight(Direction % 90);
        Forward(moveAmount);

        // Menghadap mengikuti dinding
        TurnRight(90);

        while (IsRunning)
        {
            // Radar terus muter
            SetTurnGunRight(999999);

            /*
                Jika aman:
                tetap patrol menempel dinding
            */
            if (safeMode)
            {
                if (wallDirection > 0)
                {
                    Forward(moveAmount - 30);
                    TurnRight(90);
                }
                else
                {
                    Back(moveAmount - 30);
                    TurnLeft(90);
                }
            }
            else
            {
                /*
                    Jika ada musuh:
                    balik arah di dinding
                    supaya tidak mudah diprediksi
                */
                wallDirection *= -1;

                if (wallDirection > 0)
                {
                    TurnRight(20);
                    Forward(120);
                }
                else
                {
                    TurnLeft(20);
                    Back(120);
                }

                // Setelah dodge kembali aman
                safeMode = true;
            }
        }
    }

    public override void OnScannedBot(ScannedBotEvent e)
    {
        // Menghitung jarak musuh
        double distance = DistanceTo(e.X, e.Y);

        // Jika ada musuh dekat
        if (distance < 300)
        {
            safeMode = false;
        }

        // Menghitung arah gun ke musuh
        double bearingFromGun = GunBearingTo(e.X, e.Y);

        // Lock target langsung
        TurnGunLeft(bearingFromGun);

        // Greedy firepower
        double firePower;

        if (distance < 120)
            firePower = 3;

        else if (distance < 350)
            firePower = 2;

        else
            firePower = 1;

        // Menembak jika aim sudah pas
        if (Math.Abs(bearingFromGun) <= 5 && GunHeat == 0)
        {
            Fire(Math.Min(firePower, Energy - 0.1));
        }

        // Radar tetap lock
        Rescan();
    }

    public override void OnHitByBullet(HitByBulletEvent e)
    {
        // Jika ditembak
        // langsung balik arah di dinding
        safeMode = false;
    }

    public override void OnHitBot(HitBotEvent e)
    {
        // Damage maksimum saat dekat
        Fire(3);

        // Menjauh sedikit
        Back(80);

        // Balik arah
        wallDirection *= -1;
    }

    public override void OnHitWall(HitWallEvent e)
    {
        /*
            Tetap dekat dinding
            jangan masuk tengah
        */
        Back(20);

        TurnRight(10);
    }
}