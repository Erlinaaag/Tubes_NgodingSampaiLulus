using System;
using System.Drawing;
using Robocode.TankRoyale.BotApi;
using Robocode.TankRoyale.BotApi.Events;

public class MyBot2 : Bot
{
    // =========================
    // CONFIGURATION
    // =========================
    private const double MAX_RADAR_TURN = 360;
    private const double ORBIT_DISTANCE = 250;
    private const double WALL_MARGIN = 80;

    // =========================
    // STATE
    // =========================
    private bool moveDirection = true;   // true = forward, false = backward
    private bool enemyLocked = false;
    private long lastScanTurn = -1;

    // Enemy data
    private double enemyX;
    private double enemyY;
    private double enemySpeed;
    private double enemyHeading;

    // =========================
    // ENTRY POINT
    // =========================
    static void Main()
    {
        new MyBot2().Start();
    }

    public MyBot2() : base(BotInfo.FromFile("MyBot2.json"))
    {
    }

    // =========================
    // MAIN LOOP
    // =========================
    public override void Run()
    {
        InitializeColors();
        InitializeBehavior();

        while (IsRunning)
        {
            // Jika tidak ada scan baru, radar tetap berputar
            if (TurnNumber - lastScanTurn > 1)
            {
                enemyLocked = false;
                SetTurnRadarRight(MAX_RADAR_TURN);
            }

            // Gerakan default (zig-zag)
            if (!enemyLocked)
            {
                SearchMovement();
                SetTurnGunRight(20);
            }

            // Hindari area tepi arena
            AvoidWalls();

            Go();
        }
    }

    // =========================
    // INITIALIZATION
    // =========================
    private void InitializeColors()
    {
        BodyColor = Color.DarkBlue;
        TurretColor = Color.Black;
        RadarColor = Color.Gold;
        BulletColor = Color.Red;
        ScanColor = Color.Orange;
        TracksColor = Color.Silver;
        GunColor = Color.DimGray;
    }

    private void InitializeBehavior()
    {
        // Gun tidak ikut berputar saat body berputar
        AdjustGunForBodyTurn = true;

        // Radar tidak ikut berputar saat gun berputar
        AdjustRadarForGunTurn = true;
    }

    // =========================
    // SEARCH MOVEMENT
    // =========================
    private void SearchMovement()
    {
        SetTurnRight(35);

        if (moveDirection)
            SetForward(150);
        else
            SetBack(150);

        moveDirection = !moveDirection;
    }

    // =========================
    // ENEMY SCANNED
    // =========================
    public override void OnScannedBot(ScannedBotEvent e)
    {
        enemyLocked = true;
        lastScanTurn = TurnNumber;

        // Simpan data musuh
        enemyX = e.X;
        enemyY = e.Y;
        enemySpeed = e.Speed;
        enemyHeading = e.Direction;

        double distance = DistanceTo(enemyX, enemyY);

        // 1. Radar Lock
        LockRadar();

        // 2. Predictive Targeting
        AimAndFire(distance);

        // 3. Orbit Movement
        OrbitEnemy(distance);

        Go();
    }

    // =========================
    // RADAR LOCK
    // =========================
    private void LockRadar()
    {
        double radarTurn = RadarBearingTo(enemyX, enemyY);

        // Overturn agar radar tidak kehilangan target
        SetTurnRadarRight(radarTurn * 2);
    }

    // =========================
    // AIM + FIRE
    // =========================
    private void AimAndFire(double distance)
    {
        double firePower = CalculateFirePower(distance);
        double bulletSpeed = 20 - (3 * firePower);

        // Prediksi posisi musuh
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

        // Pastikan prediksi tetap di dalam arena
        predictedX = Clamp(predictedX, WALL_MARGIN, ArenaWidth - WALL_MARGIN);
        predictedY = Clamp(predictedY, WALL_MARGIN, ArenaHeight - WALL_MARGIN);

        // Putar gun ke posisi prediksi
        double gunTurn = GunBearingTo(predictedX, predictedY);
        SetTurnGunRight(gunTurn);

        // Tembak hanya jika aim cukup akurat dan energi cukup
        if (Math.Abs(gunTurn) < 5 && Energy > firePower)
        {
            Fire(firePower);
        }
    }

    // =========================
    // FIRE POWER
    // =========================
    private double CalculateFirePower(double distance)
    {
        if (Energy < 15)
            return 1.0;

        if (distance < 100)
            return 3.0;

        if (distance < 250)
            return 2.5;

        if (distance < 450)
            return 2.0;

        return 1.2;
    }

    // =========================
    // MOVEMENT AROUND ENEMY
    // =========================
    private void OrbitEnemy(double distance)
    {
        // Bergerak melingkari musuh
        double turn = BearingTo(enemyX, enemyY) + 90;

        // Zig-zag untuk menghindari prediksi lawan
        turn += moveDirection ? 25 : -25;

        SetTurnRight(turn);

        if (distance > ORBIT_DISTANCE)
        {
            SetForward(140);
        }
        else
        {
            SetBack(100);
        }
    }

    // =========================
    // WALL AVOIDANCE
    // =========================
    private void AvoidWalls()
    {
        if (X < WALL_MARGIN ||
            X > ArenaWidth - WALL_MARGIN ||
            Y < WALL_MARGIN ||
            Y > ArenaHeight - WALL_MARGIN)
        {
            SetBack(120);
            SetTurnRight(90);
            moveDirection = !moveDirection;
        }
    }

    // =========================
    // HIT BY BULLET
    // =========================
    public override void OnHitByBullet(HitByBulletEvent e)
    {
        // Dodge movement
        SetTurnRight(60);

        if (moveDirection)
            SetBack(120);
        else
            SetForward(120);

        moveDirection = !moveDirection;

        Go();
    }

    // =========================
    // HIT WALL
    // =========================
    public override void OnHitWall(HitWallEvent e)
    {
        SetBack(150);
        SetTurnRight(120);

        moveDirection = !moveDirection;

        Go();
    }

    // =========================
    // HIT ROBOT
    // =========================
    public override void OnHitBot(HitBotEvent e)
    {
        // Arahkan gun ke lawan
        SetTurnGunRight(GunBearingTo(e.X, e.Y));

        // Tembak kuat jika energi cukup
        Fire(Energy > 20 ? 3 : 1.5);

        // Dorong lawan
        SetTurnRight(BearingTo(e.X, e.Y));
        SetForward(80);

        Go();
    }

    // =========================
    // UTILITIES
    // =========================
    private static double ToRadians(double degree)
    {
        return degree * Math.PI / 180.0;
    }

    private static double Clamp(double value, double min, double max)
    {
        if (value < min) return min;
        if (value > max) return max;
        return value;
    }
}