using System;
using System.Drawing;
using Robocode.TankRoyale.BotApi;
using Robocode.TankRoyale.BotApi.Events;

public class MyBot2 : Bot
{
    // ==========================
    // TARGET SYSTEM
    // ==========================
    private int targetId = -1;
    private bool hasTarget = false;

    private double targetX;
    private double targetY;
    private double targetDistance = double.MaxValue;

    private bool returningToCenter = false;

    static void Main(string[] args)
    {
        new MyBot2().Start();
    }

    MyBot2() : base(BotInfo.FromFile("MyBot2.json")) { }

    // ==========================
    // RUN
    // ==========================
    public override void Run()
    {
        // COLORS
        BodyColor = Color.Black;
        TurretColor = Color.Red;
        RadarColor = Color.Cyan;
        BulletColor = Color.Yellow;
        ScanColor = Color.White;

        // Body tidak ganggu turret
        AdjustGunForBodyTurn = true;

        // Turret tidak ganggu radar
        AdjustRadarForGunTurn = true;

        while (IsRunning)
        {
            // Belum ada target -> scan penuh
            if (!hasTarget)
            {
                SetTurnRadarRight(360);
            }
            else if (!returningToCenter)
            {
                HuntTarget();
            }

            Go();
        }
    }

    // ==========================
    // SCAN BOT
    // ==========================
    public override void OnScannedBot(ScannedBotEvent e)
    {
        double distance = DistanceTo(e.X, e.Y);

        // Lock target terdekat
        if (!hasTarget ||
            e.ScannedBotId == targetId ||
            distance < targetDistance)
        {
            hasTarget = true;
            targetId = e.ScannedBotId;
        }

        // Ignore target lain
        if (e.ScannedBotId != targetId)
            return;

        targetX = e.X;
        targetY = e.Y;
        targetDistance = distance;

        // ==========================
        // RADAR HARD LOCK
        // ==========================
        double radarTurn = RadarBearingTo(targetX, targetY);

        // Overshoot radar supaya tidak lepas
        radarTurn += radarTurn > 0 ? 20 : -20;

        SetTurnRadarLeft(radarTurn);

        // ==========================
        // GUN LOCK
        // ==========================
        double gunTurn = GunBearingTo(targetX, targetY);

        SetTurnGunLeft(gunTurn);

        // ==========================
        // STOP SAAT TEMBAK
        // ==========================
        Stop();

        // Power adaptif
        double firePower;

        if (distance < 100)
            firePower = 3;
        else if (distance < 250)
            firePower = 2.5;
        else
            firePower = 2;

        // ==========================
        // TEMBAK CEPAT & TEPAT
        // ==========================
        if (GunHeat == 0 &&
            Math.Abs(gunTurn) <= 2)
        {
            Fire(Math.Min(firePower, Energy - 0.1));
        }

        // Gerak sedikit saja biar susah ditembak
        if (distance > 140)
        {
            SetTurnRight(10);
            SetForward(30);
        }

        Resume();

        // Scan ulang cepat
        Rescan();
    }

    // ==========================
    // KEJAR TARGET
    // ==========================
    private void HuntTarget()
    {
        double bearing = BearingTo(targetX, targetY);

        // Hadap target
        SetTurnLeft(bearing);

        // Jalan sedikit saja
        SetForward(50);
    }

    // ==========================
    // HIT WALL
    // ==========================
    public override void OnHitWall(HitWallEvent e)
    {
        returningToCenter = true;

        Stop();

        // Diam sebentar sambil scan
        TurnGunRight(90);

        // Tengah arena
        double centerX = ArenaWidth / 2;
        double centerY = ArenaHeight / 2;

        // Hadap tengah
        double bearing = BearingTo(centerX, centerY);
        TurnLeft(bearing);

        // Balik ke tengah
        Forward(250);

        returningToCenter = false;

        Resume();
    }

    // ==========================
    // TABRAK BOT
    // ==========================
    public override void OnHitBot(HitBotEvent e)
    {
        Fire(3);

        // Sedikit dorong
        Forward(50);
    }

    // ==========================
    // KENA PELURU
    // ==========================
    public override void OnHitByBullet(HitByBulletEvent e)
    {
        // Dodge kecil
        TurnRight(20);
        Forward(35);
    }

    // ==========================
    // TARGET MATI
    // ==========================
    public override void OnBotDeath(BotDeathEvent e)
    {
        if (e.VictimId == targetId)
        {
            hasTarget = false;
            targetId = -1;
            targetDistance = double.MaxValue;
        }
    }

    // ==========================
    // WIN DANCE
    // ==========================
    public override void OnWonRound(WonRoundEvent e)
    {
        TurnRight(3600);
    }
}