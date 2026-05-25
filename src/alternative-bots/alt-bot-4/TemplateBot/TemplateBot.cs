using System.Drawing;
using Robocode.TankRoyale.BotApi;
using Robocode.TankRoyale.BotApi.Events;

public class TemplateBot : Bot
{
    private double bestScore = -1;
    private double targetX;
    private double targetY;
    private bool moveDirection = true;

    static void Main(string[] args)
    {
        new TemplateBot().Start();
    }

    TemplateBot() : base(BotInfo.FromFile("MyBot.json")) { }

    public override void Run()
    {
        BodyColor = Color.DarkBlue;
        TurretColor = Color.Black;
        RadarColor = Color.Yellow;
        BulletColor = Color.Red;
        ScanColor = Color.Orange;

        while (IsRunning)
        {
            bestScore = -1;

            // Radar muter terus
            TurnRadarRight(360);

            // Gerakan zig-zag
            if (moveDirection)
            {
                Forward(120);
                TurnRight(35);
            }
            else
            {
                Back(120);
                TurnLeft(35);
            }

            moveDirection = !moveDirection;
        }
    }

    public override void OnScannedBot(ScannedBotEvent evt)
    {
        double distance = DistanceTo(evt.X, evt.Y);

        // Heuristic greedy utama
        double targetScore =
            ((100 - evt.Energy) * 2)
            + (400 / distance);

        if (targetScore > bestScore)
        {
            bestScore = targetScore;
            targetX = evt.X;
            targetY = evt.Y;
        }

        // Lock target
        TurnGunLeft(GunBearingTo(evt.X, evt.Y));

        // Smart fire power
        if (distance < 100)
            Fire(3);
        else if (distance < 250)
            Fire(2.5);
        else if (distance < 400)
            Fire(2);
        else
            Fire(1);

        // Dekati target sedikit
        TurnRight(DirectionTo(targetX, targetY) / 10);
    }

    public override void OnHitByBullet(HitByBulletEvent evt)
    {
        // Dodge
        TurnRight(90);
        Forward(120);
    }

    public override void OnHitWall(HitWallEvent evt)
    {
        Back(100);
        TurnRight(120);
    }

    public override void OnHitBot(HitBotEvent evt)
    {
        // Ramming opportunistic
        Fire(3);
        Forward(50);
    }
}