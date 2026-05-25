using System;
using System.Drawing;
using Robocode.TankRoyale.BotApi;
using Robocode.TankRoyale.BotApi.Events;

// ==========================================
// BOT 2: SURVIVAL EXPERT - Maximize Survival Score
// ==========================================

public class SurvivalExpertBot : Bot
{
    private const double WALL_MARGIN = 100;
    private const double SAFE_ENERGY = 25;
    private const double CRITICAL_ENERGY = 10;
    private const double DANGER_DISTANCE = 150;

    private bool moveDirection = true;
    private bool enemyLocked = false;
    private long lastScanTurn = -1;
    private Random rand = new Random();

    private double enemyX, enemyY, enemySpeed, enemyHeading, enemyEnergy;
    private bool incomingBullet = false;
    private double bulletThreatBearing = 0;

    static void Main() => new SurvivalExpertBot().Start();

    public SurvivalExpertBot() : base(BotInfo.FromFile("SurvivalExpertBot.json")) { }

    public override void Run()
    {
        BodyColor = Color.FromArgb(34, 139, 34); // ForestGreen
        TurretColor = Color.White;
        RadarColor = Color.Cyan;
        BulletColor = Color.Orange;
        
        AdjustGunForBodyTurn = true;
        AdjustRadarForGunTurn = true;

        while (IsRunning)
        {
            // PRIORITY 1: Bullet threat - DODGE!
            if (incomingBullet && Energy > CRITICAL_ENERGY)
            {
                DodgeBullet();
                incomingBullet = false;
                Go();
                continue;
            }

            // PRIORITY 2: Critical survival
            if (Energy < CRITICAL_ENERGY)
            {
                EmergencySurvival();
                Go();
                continue;
            }

            // PRIORITY 3: No enemy
            if (!enemyLocked || TurnNumber - lastScanTurn > 2)
            {
                enemyLocked = false;
                PatrolMode();
                Go();
                continue;
            }

            // PRIORITY 4: Normal - Defensive attack
            DefensiveAttack();

            Go();
        }
    }

    // Strategy: Defensive attack - maintain distance, dodge frequently
    private void DefensiveAttack()
    {
        double distance = DistanceTo(enemyX, enemyY);

        // Radar lock
        SetTurnRadarRight(RadarBearingTo(enemyX, enemyY) * 2);

        // Conservative firing
        AimAndFire(distance);

        // Defensive movement
        DefensiveMovement(distance);
    }

    private void AimAndFire(double distance)
    {
        // Conservative power - simpan energi
        double firePower = Math.Min(2.0, Energy / 30);
        
        if (Energy < SAFE_ENERGY) firePower = 1.0;
        
        double bulletSpeed = 20 - (3 * firePower);
        double timeToHit = distance / bulletSpeed;

        double predX = enemyX + enemySpeed * Math.Sin(ToRadians(enemyHeading)) * timeToHit;
        double predY = enemyY + enemySpeed * Math.Cos(ToRadians(enemyHeading)) * timeToHit;

        double gunTurn = GunBearingTo(predX, predY);
        SetTurnGunRight(gunTurn);

        // Fire hanya jika sangat yakin
        if (GunHeat == 0 && Math.Abs(gunTurn) < 3 && Energy > firePower + CRITICAL_ENERGY + 5)
        {
            Fire(firePower);
        }
    }

    private void DefensiveMovement(double distance)
    {
        if (IsNearWall())
        {
            EscapeWall();
            return;
        }

        // Stay away from enemies
        double angleToEnemy = BearingTo(enemyX, enemyY);

        if (distance < DANGER_DISTANCE)
        {
            // Jauhkan diri
            double fleeAngle = angleToEnemy + 180;
            SetTurnRight(NormalizeRelativeAngle(fleeAngle - Direction));
            SetBack(80);
        }
        else if (distance > 400)
        {
            // Dekati tapi hati-hati
            SetTurnRight(NormalizeRelativeAngle(angleToEnemy - Direction));
            SetForward(60);
        }
        else
        {
            // Maintain safe distance - zigzag
            double orbit = angleToEnemy + 90;
            orbit += moveDirection ? 30 : -30;
            SetTurnRight(NormalizeRelativeAngle(orbit - Direction));
            SetForward(50);
            moveDirection = !moveDirection;
        }
    }

    private void PatrolMode()
    {
        SetTurnRadarRight(360);
        
        // Unpredictable movement
        double turn = (rand.NextDouble() > 0.5 ? 40 : -40) + (rand.NextDouble() * 20 - 10);
        SetTurnRight(turn);
        
        double dist = 60 + rand.Next(60);
        if (moveDirection) SetForward(dist);
        else SetBack(dist);
        
        moveDirection = !moveDirection;
    }

    private void EmergencySurvival()
    {
        // Langsung ke tengah
        double angle = BearingTo(ArenaWidth / 2, ArenaHeight / 2);
        SetTurnRight(NormalizeRelativeAngle(angle - Direction));
        SetForward(250);
    }

    private void DodgeBullet()
    {
        // Quick orthogonal dodge
        double angle = bulletThreatBearing + (rand.NextDouble() > 0.5 ? 90 : -90);
        SetTurnRight(NormalizeRelativeAngle(angle - Direction));
        SetForward(80);
    }

    private bool IsNearWall()
    {
        return X < WALL_MARGIN || X > ArenaWidth - WALL_MARGIN ||
               Y < WALL_MARGIN || Y > ArenaHeight - WALL_MARGIN;
    }

    private void EscapeWall()
    {
        double angle = BearingTo(ArenaWidth / 2, ArenaHeight / 2);
        SetTurnRight(NormalizeRelativeAngle(angle - Direction) + 45);
        SetForward(150);
    }

    public override void OnScannedBot(ScannedBotEvent e)
    {
        enemyLocked = true;
        lastScanTurn = TurnNumber;
        
        enemyX = e.X;
        enemyY = e.Y;
        enemySpeed = e.Speed;
        enemyHeading = e.Direction;
        enemyEnergy = e.Energy;

        // Threat detection: apakah enemy mengarahkan radar ke kita?
        double bearingToMe = BearingTo(X, Y);
        double enemyFacing = NormalizeRelativeAngle(bearingToMe - e.Direction);
        
        if (Math.Abs(enemyFacing) < 30)
        {
            // Enemy likely preparing to fire
            incomingBullet = true;
            bulletThreatBearing = bearingToMe;
        }
    }

    public override void OnHitByBullet(HitByBulletEvent e)
    {
        incomingBullet = true;
        bulletThreatBearing = BearingTo(e.Bullet.X, e.Bullet.Y);
        DodgeBullet();
    }

    public override void OnHitWall(HitWallEvent e)
    {
        SetBack(50);
        SetTurnRight(90);
    }

    public override void OnHitBot(HitBotEvent e)
    {
        if (Energy > e.Energy + 20)
        {
            Fire(3);
            SetForward(40);
        }
        else
        {
            SetBack(60);
        }
    }

    private static double ToRadians(double deg) => deg * Math.PI / 180.0;
}