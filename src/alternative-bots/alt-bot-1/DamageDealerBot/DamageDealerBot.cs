using System;
using System.Drawing;
using Robocode.TankRoyale.BotApi;
using Robocode.TankRoyale.BotApi.Events;

public class DamageDealerBot : Bot
{
    private const double WALL_MARGIN = 90;
    private const double ORBIT_DISTANCE = 220;

    private bool moveForward = true;
    private bool enemyLocked = false;
    private long lastScanTurn = -1;

    private double enemyX;
    private double enemyY;
    private double enemySpeed;
    private double enemyHeading;

    static void Main()
    {
        new DamageDealerBot().Start();
    }

    public DamageDealerBot()
        : base(BotInfo.FromFile("DamageDealerBot.json"))
    {
    }

    // ==========================================
    // RUN
    // ==========================================
    public override void Run()
    {
        BodyColor = Color.DarkBlue;
        TurretColor = Color.Black;
        RadarColor = Color.Gold;
        BulletColor = Color.Red;
        ScanColor = Color.Orange;
        TracksColor = Color.Silver;
        GunColor = Color.DimGray;

        // Body tidak ganggu gun
        AdjustGunForBodyTurn = true;

        // Gun tidak ganggu radar
        AdjustRadarForGunTurn = true;

        while (IsRunning)
        {
            // Kalau target hilang scan ulang
            if (TurnNumber - lastScanTurn > 2)
            {
                enemyLocked = false;
                SetTurnRadarRight(360);
            }

            // Gerak ringan saat tidak ada target
            if (!enemyLocked)
            {
                SetTurnRight(20);

                if (moveForward)
                    SetForward(100);
                else
                    SetBack(100);
            }

            AvoidWalls();

            Go();
        }
    }

    // ==========================================
    // SCAN BOT
    // ==========================================
    public override void OnScannedBot(ScannedBotEvent e)
    {
        enemyLocked = true;
        lastScanTurn = TurnNumber;

        enemyX = e.X;
        enemyY = e.Y;
        enemySpeed = e.Speed;
        enemyHeading = e.Direction;

        double distance = DistanceTo(enemyX, enemyY);

        // ==========================
        // RADAR HARD LOCK
        // ==========================
        double radarTurn = RadarBearingTo(enemyX, enemyY);

        // Overshoot kecil agar target tidak lepas
        radarTurn += radarTurn > 0 ? 10 : -10;

        SetTurnRadarLeft(radarTurn);

        // ==========================
        // PREDICTIVE AIM
        // ==========================
        double firePower = CalculateFirePower(distance);
        double bulletSpeed = 20 - (3 * firePower);

        double timeToHit = distance / bulletSpeed;

        double predictedX =
            enemyX +
            enemySpeed *
            Math.Sin(ToRadians(enemyHeading)) *
            timeToHit;

        double predictedY =
            enemyY +
            enemySpeed *
            Math.Cos(ToRadians(enemyHeading)) *
            timeToHit;

        predictedX = Clamp(
            predictedX,
            WALL_MARGIN,
            ArenaWidth - WALL_MARGIN);

        predictedY = Clamp(
            predictedY,
            WALL_MARGIN,
            ArenaHeight - WALL_MARGIN);

        // ==========================
        // GUN LOCK
        // ==========================
        double gunTurn =
            GunBearingTo(predictedX, predictedY);

        SetTurnGunLeft(gunTurn);

        // Stop sebentar agar aim stabil
        Stop();

        // ==========================
        // FAST ACCURATE FIRE
        // ==========================
        if (GunHeat == 0 &&
            Math.Abs(gunTurn) <= 3 &&
            Energy > firePower)
        {
            Fire(firePower);
        }

        Resume();

        // ==========================
        // SMART ORBIT
        // ==========================
        OrbitEnemy(distance);

        Rescan();
    }

    // ==========================================
    // FIRE POWER
    // ==========================================
    private double CalculateFirePower(double distance)
    {
        if (Energy < 20)
            return 1.2;

        if (distance < 100)
            return 3;

        if (distance < 250)
            return 2.5;

        return 2;
    }

    // ==========================================
    // ORBIT MOVEMENT
    // ==========================================
    private void OrbitEnemy(double distance)
    {
        double turn =
            BearingTo(enemyX, enemyY) + 90;

        SetTurnRight(turn);

        // Jalan sedikit biar aim stabil
        if (distance > ORBIT_DISTANCE)
        {
            SetForward(60);
        }
        else
        {
            SetBack(40);
        }

        moveForward = !moveForward;
    }

    // ==========================================
    // WALL AVOIDANCE
    // ==========================================
    private void AvoidWalls()
    {
        if (X < WALL_MARGIN ||
            X > ArenaWidth - WALL_MARGIN ||
            Y < WALL_MARGIN ||
            Y > ArenaHeight - WALL_MARGIN)
        {
            // Balik ke tengah arena
            double centerX = ArenaWidth / 2;
            double centerY = ArenaHeight / 2;

            double bearing =
                BearingTo(centerX, centerY);

            Stop();

            TurnLeft(bearing);

            Forward(200);
        }
    }

    // ==========================================
    // HIT WALL
    // ==========================================
    public override void OnHitWall(HitWallEvent e)
    {
        Back(80);
        TurnRight(90);
    }

    // ==========================================
    // HIT BULLET
    // ==========================================
    public override void OnHitByBullet(HitByBulletEvent e)
    {
        // Dodge kecil saja
        TurnRight(25);

        if (moveForward)
            Back(60);
        else
            Forward(60);

        moveForward = !moveForward;
    }

    // ==========================================
    // HIT BOT
    // ==========================================
    public override void OnHitBot(HitBotEvent e)
    {
        TurnGunLeft(GunBearingTo(e.X, e.Y));

        Fire(Energy > 20 ? 3 : 2);

        Forward(40);
    }

    // ==========================================
    // UTILITIES
    // ==========================================
    private static double ToRadians(double degree)
    {
        return degree * Math.PI / 180;
    }

    private static double Clamp(
        double value,
        double min,
        double max)
    {
        return Math.Max(min, Math.Min(max, value));
    }
}