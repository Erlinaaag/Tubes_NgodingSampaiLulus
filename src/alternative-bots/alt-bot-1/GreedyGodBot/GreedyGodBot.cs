
using System;
using System.Drawing;
using Robocode.TankRoyale.BotApi;
using Robocode.TankRoyale.BotApi.Events;

public class GreedyGodBot : Bot
{
    Random random = new Random();

    int moveDirection = 1;

    double enemyX;
    double enemyY;

    static void Main(string[] args)
    {
        new GreedyGodBot().Start();
    }

    GreedyGodBot() : base(BotInfo.FromFile("GreedyGodBot.json")) { }

    public override void Run()
    {
        BodyColor = Color.Black;
        TurretColor = Color.Red;
        RadarColor = Color.Yellow;
        BulletColor = Color.OrangeRed;
        GunColor = Color.White;
        ScanColor = Color.Cyan;
        TracksColor = Color.DarkGray;

        AdjustGunForBodyTurn = true;
        AdjustRadarForGunTurn = true;

        while (IsRunning)
        {
            // radar muter terus
            TurnRadarRight(360);

            // movement anti aim
            AntiGravityMovement();

            // hindari tembok
            AvoidWalls();
        }
    }

    // =====================================
    // SAAT SCAN MUSUH
    // =====================================
    public override void OnScannedBot(ScannedBotEvent e)
    {
        enemyX = e.X;
        enemyY = e.Y;

        double distance = DistanceTo(enemyX, enemyY);

        // =====================================
        // PREDICTIVE TARGETING
        // =====================================

        double bulletSpeed = 20 - (3 * 3);

        double time = distance / bulletSpeed;

        double futureX =
            enemyX +
            Math.Sin(ToRadians(e.Direction)) *
            e.Speed *
            time;

        double futureY =
            enemyY +
            Math.Cos(ToRadians(e.Direction)) *
            e.Speed *
            time;

        double aimDirection =
            BearingTo(futureX, futureY);

        TurnGunRight(
            NormalizeRelativeAngle(
                aimDirection - GunDirection
            )
        );

        // =====================================
        // SMART FIRE POWER
        // =====================================

        double firePower;

        if (distance < 100)
            firePower = 3;
        else if (distance < 250)
            firePower = 2;
        else
            firePower = 1;

        if (Energy < 20)
            firePower = 0.8;

        // tembak hanya kalau aim bagus
        if (GunHeat == 0 &&
            Math.Abs(
                NormalizeRelativeAngle(
                    aimDirection - GunDirection
                )
            ) < 5)
        {
            Fire(firePower);
        }

        // =====================================
        // STRAFING MOVEMENT
        // =====================================

        TurnRight(
            NormalizeRelativeAngle(
                BearingTo(enemyX, enemyY) + 90
            )
        );

        Forward(120 * moveDirection);

        // random ganti arah
        if (random.NextDouble() > 0.9)
        {
            moveDirection *= -1;
        }
    }

    // =====================================
    // KENA PELURU
    // =====================================
    public override void OnHitByBullet(HitByBulletEvent e)
    {
        moveDirection *= -1;

        TurnRight(random.Next(45, 135));

        Forward(200 * moveDirection);
    }

    // =====================================
    // NABRAK TEMBOK
    // =====================================
    public override void OnHitWall(HitWallEvent e)
    {
        moveDirection *= -1;

        Back(150);

        TurnRight(90);
    }

    // =====================================
    // NABRAK BOT
    // =====================================
    public override void OnHitBot(HitBotEvent e)
    {
        if (GunHeat == 0)
        {
            Fire(3);
        }

        Back(100);

        TurnRight(45);
    }

    // =====================================
    // MOVEMENT PINTAR
    // =====================================
    void AntiGravityMovement()
    {
        Forward((100 + random.Next(100)) * moveDirection);

        TurnRight(random.Next(20, 50));

        if (random.NextDouble() > 0.95)
        {
            moveDirection *= -1;
        }
    }

    // =====================================
    // HINDARI TEMBOK
    // =====================================
    void AvoidWalls()
    {
        double margin = 100;

        if (X < margin ||
            X > ArenaWidth - margin ||
            Y < margin ||
            Y > ArenaHeight - margin)
        {
            moveDirection *= -1;

            TurnRight(90);

            Forward(200);
        }
    }

    // =====================================
    // UTIL
    // =====================================
    double ToRadians(double degrees)
    {
        return degrees * Math.PI / 180.0;
    }
}