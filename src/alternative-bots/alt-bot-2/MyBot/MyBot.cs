using System;
using System.Drawing;
using Robocode.TankRoyale.BotApi;
using Robocode.TankRoyale.BotApi.Events;

public class MyBot : Bot
{
    private bool moveDirection = true;

    private const double WALL_MARGIN = 80;
    private const double SAFE_ENERGY = 20;

    static void Main()
    {
        new MyBot().Start();
    }

    MyBot() : base(BotInfo.FromFile("MyBot.json")) { }

    public override void Run()
    {
        BodyColor = Color.DarkBlue;
        TurretColor = Color.Black;
        RadarColor = Color.Yellow;
        BulletColor = Color.Red;
        ScanColor = Color.Orange;

        AdjustGunForBodyTurn = true;
        AdjustRadarForGunTurn = true;

        while (IsRunning)
        {
            // Radar sweep terus
            SetTurnRadarRight(360);

            // Pilih movement berdasarkan energy
            if (Energy < 10)
                SafeRetreat();
            else
                GreedyMovement();

            Go();
        }
    }

    // =========================================
    // MOVEMENT UTAMA
    // =========================================
    private void GreedyMovement()
    {
        // Hindari tembok
        if (X < WALL_MARGIN ||
            X > ArenaWidth - WALL_MARGIN ||
            Y < WALL_MARGIN ||
            Y > ArenaHeight - WALL_MARGIN)
        {
            SetTurnRight(NormalizeRelativeAngle(180 - Direction));
            SetForward(200);
            return;
        }

        // Zig-zag movement
        double forward = Energy < SAFE_ENERGY ? 80 : 160;
        double turn = moveDirection ? 35 : -35;

        SetTurnRight(turn);
        SetForward(forward);

        moveDirection = !moveDirection;
    }

    private void SafeRetreat()
    {
        double centerX = ArenaWidth / 2.0;
        double centerY = ArenaHeight / 2.0;

        double angleToCenter = BearingTo(centerX, centerY);

        SetTurnRight(angleToCenter);
        SetForward(100);
    }

    // =========================================
    // SCAN ENEMY
    // =========================================
    public override void OnScannedBot(ScannedBotEvent e)
    {
        double enemyX = e.X;
        double enemyY = e.Y;

        double distance = DistanceTo(enemyX, enemyY);

        // Radar lock
        double radarTurn = RadarBearingTo(enemyX, enemyY);
        SetTurnRadarRight(radarTurn * 2);

        // Hitung profit engagement
        double enemyEnergy = e.Energy;

        double profitScore =
            ComputeProfitability(distance, enemyEnergy, e.Speed);

        // Tentukan firepower
        double firePower =
            ChooseFirePower(distance, profitScore);

        // Predictive aiming
        double bulletSpeed = 20 - (3 * firePower);

        double timeToHit =
            Math.Max(0.1, distance / bulletSpeed);

        double futureX =
            enemyX +
            e.Speed *
            Math.Sin(ToRadians(e.Direction)) *
            timeToHit;

        double futureY =
            enemyY +
            e.Speed *
            Math.Cos(ToRadians(e.Direction)) *
            timeToHit;

        double gunTurn = GunBearingTo(futureX, futureY);

        SetTurnGunRight(gunTurn);

        bool aimPrecise = Math.Abs(gunTurn) < 6;

        bool enoughEnergyReserve =
            Energy - firePower >= Math.Min(6, SAFE_ENERGY / 2);

        bool lowIncomingThreat =
            e.Speed < 3 || distance > 120;

        // Menembak
        if (GunHeat == 0 &&
            aimPrecise &&
            enoughEnergyReserve &&
            (profitScore > 0.2 || lowIncomingThreat))
        {
            // Finishing low HP enemy
            if (enemyEnergy < 12 &&
                distance < 200 &&
                Energy > 8)
            {
                Fire(Math.Min(3, firePower + 1));
            }
            else
            {
                Fire(firePower);
            }
        }

        // Movement vs enemy
        ExecuteGreedyMovementVsEnemy(
            enemyX,
            enemyY,
            distance,
            profitScore
        );

        Go();
    }

    // =========================================
    // PROFIT HEURISTIC
    // =========================================
    private double ComputeProfitability(
        double distance,
        double enemyEnergy,
        double enemySpeed)
    {
        double dScore =
            Math.Max(
                0,
                1 - distance / Math.Max(ArenaWidth, ArenaHeight)
            );

        double eScore =
            Math.Max(
                0,
                (40 - enemyEnergy) / 40.0
            );

        double sPenalty =
            Math.Min(
                1,
                enemySpeed / 8.0
            );

        double score =
            0.6 * dScore +
            0.4 * eScore -
            0.3 * sPenalty;

        return Math.Max(-1, Math.Min(1, score));
    }

    // =========================================
    // FIREPOWER
    // =========================================
    private double ChooseFirePower(
        double distance,
        double profitScore)
    {
        if (Energy < SAFE_ENERGY)
            return 1;

        if (distance < 120)
            return profitScore > 0.1 ? 3 : 2;

        if (distance < 250)
            return profitScore > 0.2 ? 2 : 1;

        return 1;
    }

    // =========================================
    // MOVEMENT VS ENEMY
    // =========================================
    private void ExecuteGreedyMovementVsEnemy(
        double enemyX,
        double enemyY,
        double distance,
        double profitScore)
    {
        // Low HP -> retreat
        if (Energy < 12)
        {
            double fleeAngle =
                BearingTo(enemyX, enemyY) + 180;

            SetTurnRight(fleeAngle);
            SetBack(140);

            return;
        }

        // Hindari wall
        if (X < WALL_MARGIN ||
            X > ArenaWidth - WALL_MARGIN ||
            Y < WALL_MARGIN ||
            Y > ArenaHeight - WALL_MARGIN)
        {
            SetTurnRight(
                NormalizeRelativeAngle(180 - Direction)
            );

            SetForward(180);

            return;
        }

        // Orbit movement
        if (distance < 220 && profitScore > 0)
        {
            double orbit =
                BearingTo(enemyX, enemyY) + 90;

            orbit += moveDirection ? 25 : -25;

            SetTurnRight(orbit);
            SetForward(120);
        }
        else
        {
            if (profitScore > 0.2)
            {
                // Mendekat
                if (distance > 200)
                {
                    SetTurnRight(
                        BearingTo(enemyX, enemyY)
                    );

                    SetForward(140);
                }
                // Menjauh
                else if (distance < 100)
                {
                    SetTurnRight(
                        BearingTo(enemyX, enemyY) + 180
                    );

                    SetBack(100);
                }
            }
            else
            {
                // Patrol zig-zag
                double turn =
                    moveDirection ? 35 : -35;

                SetTurnRight(turn);
                SetForward(160);
            }
        }

        moveDirection = !moveDirection;
    }

    // =========================================
    // KENA PELURU
    // =========================================
    public override void OnHitByBullet(HitByBulletEvent e)
    {
        SetTurnRight(moveDirection ? 120 : -120);

        if (moveDirection)
            SetForward(180);
        else
            SetBack(180);

        moveDirection = !moveDirection;

        Go();
    }

    // =========================================
    // TABRAK TEMBOK
    // =========================================
    public override void OnHitWall(HitWallEvent e)
    {
        SetBack(120);
        SetTurnRight(120);

        Go();
    }

    // =========================================
    // TABRAK BOT
    // =========================================
    public override void OnHitBot(HitBotEvent e)
    {
        double distance =
            DistanceTo(e.X, e.Y);

        // Agresif jika unggul energy
        if (Energy > e.Energy + 20 &&
            distance < 90)
        {
            SetTurnGunRight(
                GunBearingTo(e.X, e.Y)
            );

            if (GunHeat == 0 && Energy > 6)
                Fire(3);

            SetForward(120);
        }
        else
        {
            SetBack(120);
            SetTurnRight(60);
        }

        Go();
    }

    // =========================================
    // UTIL
    // =========================================
    private double ToRadians(double degree)
    {
        return degree * Math.PI / 180.0;
    }
}