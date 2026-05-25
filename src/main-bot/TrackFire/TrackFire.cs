using System;
using System.Drawing;
using Robocode.TankRoyale.BotApi;
using Robocode.TankRoyale.BotApi.Events;

public class DamageDealerBot : Bot
{
    // ==========================
    // CONFIG
    // ==========================
    private const double WALL_MARGIN = 130;
    private const double CRITICAL_ENERGY = 8;

    private readonly Random rand = new();

    private bool moveDirection = true;
    private bool radarDirection = true;

    // Enemy tracking
    private double enemyX;
    private double enemyY;
    private double enemySpeed;
    private double enemyHeading;

    private bool targetLocked = false;
    private long lastScanTurn = 0;

    // Dodge
    private bool dodgeMode = false;
    private double dodgeAngle = 0;

    // ==========================
    // MAIN
    // ==========================
    static void Main()
    {
        new DamageDealerBot().Start();
    }

    public DamageDealerBot()
        : base(BotInfo.FromFile("DamageDealerBot.json"))
    {
    }

    public override void Run()
    {
        BodyColor = Color.DarkBlue;
        TurretColor = Color.Gold;
        RadarColor = Color.Lime;
        BulletColor = Color.Red;

        AdjustGunForBodyTurn = true;
        AdjustRadarForGunTurn = true;

        while (IsRunning)
        {
            // Radar sweep 180°
            if (!targetLocked ||
                TurnNumber - lastScanTurn > 6)
            {
                targetLocked = false;

                TurnGunRight(
                    radarDirection
                    ? 180
                    : -180);

                radarDirection =
                    !radarDirection;
            }

            // Anti wall
            if (IsNearWall())
            {
                EscapeWall();
                Go();
                continue;
            }

            // Dodge bullet
            if (dodgeMode)
            {
                DoDodge();
                dodgeMode = false;
            }
            else
            {
                Move();
            }

            Go();
        }
    }

    // ==========================
    // MOVEMENT
    // ==========================
    private void Move()
    {
        if (TurnNumber % 30 == 0)
        {
            moveDirection =
                !moveDirection;
        }

        if (targetLocked)
        {
            double angle =
                BearingTo(
                    enemyX,
                    enemyY);

            // Orbit lebih agresif
            double moveAngle =
                angle +
                (moveDirection
                    ? 70
                    : -70);

            double turn =
                NormalizeRelativeAngle(
                    moveAngle - Direction);

            turn =
                Math.Clamp(
                    turn,
                    -25,
                    25);

            SetTurnRight(turn);
        }
        else
        {
            SetTurnRight(
                rand.Next(-10, 11));
        }

        MaxSpeed = 7;

        if (moveDirection)
        {
            SetForward(100);
        }
        else
        {
            SetBack(100);
        }
    }

    // ==========================
    // ESCAPE WALL
    // ==========================
    private void EscapeWall()
    {
        double centerX =
            ArenaWidth / 2;

        double centerY =
            ArenaHeight / 2;

        double angle =
            BearingTo(
                centerX,
                centerY);

        double turn =
            NormalizeRelativeAngle(
                angle - Direction);

        SetTurnRight(turn);

        MaxSpeed = 6;

        SetForward(180);
    }

    private bool IsNearWall()
    {
        return
            X < WALL_MARGIN ||
            X > ArenaWidth - WALL_MARGIN ||
            Y < WALL_MARGIN ||
            Y > ArenaHeight - WALL_MARGIN;
    }

    // ==========================
    // DODGE
    // ==========================
    private void DoDodge()
    {
        double turn =
            NormalizeRelativeAngle(
                dodgeAngle - Direction);

        SetTurnRight(turn);

        MaxSpeed = 8;

        if (rand.NextDouble() > 0.5)
        {
            SetForward(90);
        }
        else
        {
            SetBack(90);
        }
    }

    // ==========================
    // TARGET + FIRE
    // ==========================
    public override void OnScannedBot(
        ScannedBotEvent e)
    {
        targetLocked = true;
        lastScanTurn = TurnNumber;

        enemyX = e.X;
        enemyY = e.Y;
        enemySpeed = e.Speed;
        enemyHeading = e.Direction;

        double distance =
            DistanceTo(
                e.X,
                e.Y);

        // Predictive aim
        double firePower =
            distance < 100 ? 3 :
            distance < 250 ? 2.5 :
            1.8;

        double bulletSpeed =
            20 - (3 * firePower);

        double time =
            distance / bulletSpeed;

        double predictedX =
            e.X +
            enemySpeed *
            Math.Sin(
                enemyHeading *
                Math.PI / 180)
            * time;

        double predictedY =
            e.Y +
            enemySpeed *
            Math.Cos(
                enemyHeading *
                Math.PI / 180)
            * time;

        double gunTurn =
            GunBearingTo(
                predictedX,
                predictedY);

        TurnGunRight(gunTurn);

        // Radar lock lebih gacor
        double radarTurn =
            RadarBearingTo(
                e.X,
                e.Y);

        SetTurnRadarRight(
            radarTurn * 2.5);

        // Tembak agresif
        if (Math.Abs(gunTurn) < 10
            && GunHeat == 0
            && Energy > CRITICAL_ENERGY)
        {
            Fire(firePower);
        }

        // Spam rescan
        Rescan();
    }

    // ==========================
    // EVENTS
    // ==========================
    public override void OnHitByBullet(
        HitByBulletEvent e)
    {
        dodgeMode = true;

        dodgeAngle =
            BearingTo(
                e.Bullet.X,
                e.Bullet.Y)
            +
            (rand.NextDouble() > 0.5
                ? 90
                : -90);
    }

    public override void OnHitWall(
        HitWallEvent e)
    {
        moveDirection =
            !moveDirection;

        EscapeWall();
    }

    public override void OnHitBot(
        HitBotEvent e)
    {
        double gunTurn =
            GunBearingTo(
                e.X,
                e.Y);

        TurnGunRight(gunTurn);

        if (GunHeat == 0)
        {
            Fire(3);
        }

        SetBack(70);
    }

    public override void OnWonRound(
        WonRoundEvent e)
    {
        TurnRight(3600);
    }
}