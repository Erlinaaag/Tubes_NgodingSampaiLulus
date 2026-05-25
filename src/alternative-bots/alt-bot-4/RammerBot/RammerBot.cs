using System;
using System.Drawing;
using Robocode.TankRoyale.BotApi;
using Robocode.TankRoyale.BotApi.Events;

// ==========================================
// BOT 3: RAMMER - Maximize Ram Damage (2x)
// ==========================================

public class RammerBot : Bot
{
    private const double WALL_MARGIN = 100;
    private const double SAFE_ENERGY = 30;
    private const double CRITICAL_ENERGY = 12;

    private bool moveDirection = true;
    private bool enemyLocked = false;
    private long lastScanTurn = -1;
    private Random rand = new Random();

    private double enemyX, enemyY, enemySpeed, enemyHeading, enemyEnergy;

    static void Main() => new RammerBot().Start();

    public RammerBot() : base(BotInfo.FromFile("RammerBot.json")) { }

    public override void Run()
    {
        BodyColor = Color.FromArgb(139, 0, 0); // DarkRed
        TurretColor = Color.Silver;
        RadarColor = Color.Red;
        BulletColor = Color.Yellow;
        
        AdjustGunForBodyTurn = true;
        AdjustRadarForGunTurn = true;

        while (IsRunning)
        {
            if (Energy < CRITICAL_ENERGY)
            {
                SurvivalMode();
                Go();
                continue;
            }

            if (!enemyLocked || TurnNumber - lastScanTurn > 2)
            {
                enemyLocked = false;
                SearchMode();
                Go();
                continue;
            }

            if (enemyLocked)
            {
                AttackMode();
            }

            Go();
        }
    }

    // Strategy: Ramming - maximize ram damage
    private void AttackMode()
    {
        double distance = DistanceTo(enemyX, enemyY);

        // Radar lock
        SetTurnRadarRight(RadarBearingTo(enemyX, enemyY) * 2);

        // Aim quickly untuk backup
        double gunTurn = GunBearingTo(enemyX, enemyY);
        SetTurnGunRight(gunTurn);

        // Decision: RAM or shoot
        if (ShouldRam(distance))
        {
            ExecuteRam(distance);
        }
        else
        {
            ShootAndChase(distance);
        }
    }

    // Decision: Should we ram?
    private bool ShouldRam(double distance)
    {
        // Ram jika: enemyHP rendah ATAU jarak dekat ATAU kita punya advantage
        if (enemyEnergy < 20 && Energy > enemyEnergy + 10)
            return true;
        
        if (distance < 80)
            return true;
        
        if (distance < 150 && Energy > enemyEnergy + 25)
            return true;
        
        return false;
    }

    // Execute ram attack
    private void ExecuteRam(double distance)
    {
        double angle = BearingTo(enemyX, enemyY);
        SetTurnRight(NormalizeRelativeAngle(angle - Direction));

        // Accelerate untuk ram damage (menggunakan SetForward)
        SetForward(150);
        
        // Backup shoot
        if (GunHeat == 0 && Energy > 5)
        {
            Fire(Math.Min(2, Energy / 20));
        }
    }

    // Shoot and chase
    private void ShootAndChase(double distance)
    {
        // Quick shots
        double firePower = distance < 200 ? 2.0 : 1.5;
        
        double bulletSpeed = 20 - (3 * firePower);
        double timeToHit = distance / bulletSpeed;

        double predX = enemyX + enemySpeed * Math.Sin(ToRadians(enemyHeading)) * timeToHit;
        double predY = enemyY + enemySpeed * Math.Cos(ToRadians(enemyHeading)) * timeToHit;

        double gunTurn = GunBearingTo(predX, predY);
        SetTurnGunRight(gunTurn);

        if (GunHeat == 0 && Math.Abs(gunTurn) < 5 && Energy > firePower + CRITICAL_ENERGY)
        {
            Fire(firePower);
        }

        // Movement - chase
        double angleToEnemy = BearingTo(enemyX, enemyY);
        
        if (distance > 250)
        {
            SetTurnRight(NormalizeRelativeAngle(angleToEnemy - Direction));
            SetForward(100);
        }
        else if (distance < 100)
        {
            // Orbit
            double orbit = angleToEnemy + 90;
            orbit += moveDirection ? 25 : -25;
            SetTurnRight(NormalizeRelativeAngle(orbit - Direction));
            SetForward(60);
            moveDirection = !moveDirection;
        }
        else
        {
            // Maintain engagement
            SetTurnRight(NormalizeRelativeAngle(angleToEnemy - Direction));
            SetForward(80);
        }
    }

    private void SearchMode()
    {
        SetTurnRadarRight(360);
        double turn = moveDirection ? 40 : -40;
        SetTurnRight(turn);
        SetForward(100);
        moveDirection = !moveDirection;
    }

    private void SurvivalMode()
    {
        double angle = BearingTo(ArenaWidth / 2, ArenaHeight / 2);
        SetTurnRight(NormalizeRelativeAngle(angle - Direction));
        SetForward(200);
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
    }

    public override void OnHitByBullet(HitByBulletEvent e)
    {
        // Counter-ram
        double bulletAngle = BearingTo(e.Bullet.X, e.Bullet.Y);
        SetTurnRight(NormalizeRelativeAngle(bulletAngle - Direction));
        SetForward(100);
    }

    public override void OnHitWall(HitWallEvent e)
    {
        SetBack(60);
        SetTurnRight(90);
    }

    public override void OnHitBot(HitBotEvent e)
    {
        // Ram bonus from collision
        if (Energy > e.Energy + 15)
        {
            Fire(3);
            SetForward(60);
        }
        else
        {
            SetBack(60);
            SetTurnRight(90);
        }
    }

    private static double ToRadians(double deg) => deg * Math.PI / 180.0;
}