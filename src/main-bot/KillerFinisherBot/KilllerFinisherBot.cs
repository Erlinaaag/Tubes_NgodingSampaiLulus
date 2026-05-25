using System;
using System.Drawing;
using Robocode.TankRoyale.BotApi;
using Robocode.TankRoyale.BotApi.Events;

// ==========================================
// BOT 4: KILLER FINISHER - Maximize Kill Bonus (20%)
// Finishing enemy untuk bonus 20% + Survival Score
// ==========================================

public class KillerFinisherBot : Bot
{
    private const double WALL_MARGIN = 90;
    private const double SAFE_ENERGY = 20;
    private const double CRITICAL_ENERGY = 10;
    private const double FINISH_DISTANCE = 150;

    private bool moveDirection = true;
    private bool enemyLocked = false;
    private long lastScanTurn = -1;
    private Random rand = new Random();

    private double enemyX, enemyY, enemySpeed, enemyHeading, enemyEnergy;
    private int killsThisRound = 0;
    private int survivorsBonus = 0;

    static void Main() => new KillerFinisherBot().Start();

    public KillerFinisherBot() : base(BotInfo.FromFile("KillerFinisherBot.json")) { }

    public override void Run()
    {
        BodyColor = Color.FromArgb(75, 0, 130); // Indigo
        TurretColor = Color.Magenta;
        RadarColor = Color.Yellow;
        BulletColor = Color.Lime;
        
        AdjustGunForBodyTurn = true;
        AdjustRadarForGunTurn = true;

        while (IsRunning)
        {
            // PRIORITY 1: Critical survival
            if (Energy < CRITICAL_ENERGY)
            {
                SurvivalMode();
                Go();
                continue;
            }

            // PRIORITY 2: Lose target
            if (!enemyLocked || TurnNumber - lastScanTurn > 2)
            {
                enemyLocked = false;
                SearchMode();
                Go();
                continue;
            }

            // PRIORITY 3: Attack with finish logic
            if (enemyLocked)
            {
                ExecuteFinisher();
            }

            Go();
        }
    }

    // Strategy: Focus on killing weak enemies untuk bonus
    private void ExecuteFinisher()
    {
        double distance = DistanceTo(enemyX, enemyY);

        // Radar lock
        SetTurnRadarRight(RadarBearingTo(enemyX, enemyY) * 2);

        // Finisher decision
        if (enemyEnergy < 15 && distance < FINISH_DISTANCE)
        {
            // FOCUS FIRE - DOOR KEUNTUNGAN
            FinisherAttack(distance);
        }
        else
        {
            // Normal attack
            NormalAttack(distance);
        }

        // Aggressive movement
        FinisherMovement(distance);
    }

    // Maximum damage untuk finishing
    private void FinisherAttack(double distance)
    {
        // Target pada weak enemy - use max power
        double gunTurn = GunBearingTo(enemyX, enemyY);
        SetTurnGunRight(gunTurn);

        if (GunHeat == 0 && Math.Abs(gunTurn) < 6 && Energy > 8)
        {
            // MAX POWER untuk finisher
            Fire(3.0);
        }
    }

    private void NormalAttack(double distance)
    {
        // Standard targeting
        double firePower = CalculateSmartPower(distance);
        
        double bulletSpeed = 20 - (3 * firePower);
        double timeToHit = distance / bulletSpeed;

        double predX = enemyX + enemySpeed * Math.Sin(ToRadians(enemyHeading)) * timeToHit;
        double predY = enemyY + enemySpeed * Math.Cos(ToRadians(enemyHeading)) * timeToHit;

        double gunTurn = GunBearingTo(predX, predY);
        SetTurnGunRight(gunTurn);

        if (GunHeat == 0 && Math.Abs(gunTurn) < 4 && Energy > firePower + CRITICAL_ENERGY)
        {
            Fire(firePower);
        }
    }

    private double CalculateSmartPower(double distance)
    {
        // Prioritize finishing weak enemies
        if (enemyEnergy < 15 && Energy > 20)
            return 3.0;
        
        if (Energy < SAFE_ENERGY)
            return 1.0;
        
        if (distance < 150)
            return 2.5;
        else if (distance < 300)
            return 2.0;
        
        return 1.5;
    }

    // Aggressive movement untuk finish
    private void FinisherMovement(double distance)
    {
        if (IsNearWall())
        {
            EscapeWall();
            return;
        }

        double angleToEnemy = BearingTo(enemyX, enemyY);

        // Jika weak enemy, AGRESIF
        if (enemyEnergy < 20)
        {
            if (distance > 100)
            {
                // Chase!
                SetTurnRight(NormalizeRelativeAngle(angleToEnemy - Direction));
                SetForward(120);
            }
            else
            {
                // Stay close
                double orbit = angleToEnemy + 90;
                orbit += moveDirection ? 15 : -15;
                SetTurnRight(NormalizeRelativeAngle(orbit - Direction));
                SetForward(40);
                moveDirection = !moveDirection;
            }
        }
        else
        {
            // Maintain distance
            if (distance > 300)
            {
                SetTurnRight(NormalizeRelativeAngle(angleToEnemy - Direction));
                SetForward(100);
            }
            else if (distance < 120)
            {
                SetTurnRight(NormalizeRelativeAngle(angleToEnemy + 180 - Direction));
                SetBack(60);
            }
            else
            {
                double orbit = angleToEnemy + 90;
                orbit += moveDirection ? 25 : -25;
                SetTurnRight(NormalizeRelativeAngle(orbit - Direction));
                SetForward(60);
                moveDirection = !moveDirection;
            }
        }
    }

    private void SearchMode()
    {
        SetTurnRadarRight(360);
        double turn = moveDirection ? 35 : -35;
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

    private bool IsNearWall()
    {
        return X < WALL_MARGIN || X > ArenaWidth - WALL_MARGIN ||
               Y < WALL_MARGIN || Y > ArenaHeight - WALL_MARGIN;
    }

    private void EscapeWall()
    {
        double angle = BearingTo(ArenaWidth / 2, ArenaHeight / 2);
        SetTurnRight(NormalizeRelativeAngle(angle - Direction) + 30);
        SetForward(150);
    }

    // Track kills for bonus
    public override void OnBotDeath(BotDeathEvent e)
    {
        // Jika enemy mati karena kita, dapat bonus
        killsThisRound++;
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
        SetTurnRight(rand.NextDouble() > 0.5 ? 90 : -90);
        SetForward(60);
        moveDirection = !moveDirection;
    }

    public override void OnHitWall(HitWallEvent e)
    {
        SetBack(60);
        SetTurnRight(90);
    }

    public override void OnHitBot(HitBotEvent e)
    {
        if (Energy > e.Energy + 15)
        {
            Fire(3);
            SetForward(50);
        }
        else
        {
            SetBack(60);
            SetTurnRight(90);
        }
    }

    private static double ToRadians(double deg) => deg * Math.PI / 180.0;
}