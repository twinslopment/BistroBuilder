/// <summary>
/// Duración real de cada gesto del servicio. Los clips se hicieron a cámara lenta (la mano a 0,2 m/s, con pausas en las que
/// todo el cuerpo está quieto); una persona mueve la mano a 0,5-1 m/s. Claves: (instante, parte del clip).
/// </summary>
public static class BistroBuilderWaiterGestureTimings
{
    private static float F(float frame, float frames) => (frame - 1f) / (frames - 1f);

    private static readonly BistroBuilderMotionTiming Menu = new BistroBuilderMotionTiming(1.5f, .43f, 0f, F(12, 96), .37f, F(43, 96), .45f, F(49, 96), 1f, F(82, 96));
    private static readonly BistroBuilderMotionTiming Order = new BistroBuilderMotionTiming(1.7f, .6f, 0f, F(8, 90), 1f, F(60, 90));
    private static readonly BistroBuilderMotionTiming Bill = new BistroBuilderMotionTiming(1.4f, .43f, 0f, F(10, 90), .37f, F(40, 90), .45f, F(45, 90), 1f, F(79, 90));
    private static readonly BistroBuilderMotionTiming Pay = new BistroBuilderMotionTiming(2f, .6f, 0f, F(5, 120), .32f, F(35, 120), .64f, F(82, 120), 1f, F(114, 120));
    private static readonly BistroBuilderMotionTiming Water = new BistroBuilderMotionTiming(1.9f, .45f, 0f, F(5, 110), .30f, F(36, 110), .70f, F(74, 110), 1f, F(102, 110));
    private static readonly BistroBuilderMotionTiming Wine = new BistroBuilderMotionTiming(2.1f, .45f, 0f, F(6, 120), .32f, F(42, 120), .66f, F(74, 120), 1f, F(110, 120));
    private static readonly BistroBuilderMotionTiming Wipe = new BistroBuilderMotionTiming(2.8f, .5f, 0f, 0f, 1f, 1f);
    private static readonly BistroBuilderMotionTiming Pickup = new BistroBuilderMotionTiming(2.1f, .64f, 0f, .02f, 1f, 1f);
    private static readonly BistroBuilderMotionTiming Serve = new BistroBuilderMotionTiming(2.4f, .66f, 0f, .04f, 1f, .97f);
    private static readonly BistroBuilderMotionTiming Tray = new BistroBuilderMotionTiming(.8f, .64f, 0f, 0f, 1f, 1f);

    public static BistroBuilderMotionTiming For(BistroBuilderWaiterGesture gesture)
    {
        switch (gesture)
        {
            case BistroBuilderWaiterGesture.DeliverMenu: return Menu;
            case BistroBuilderWaiterGesture.TakeOrder: return Order;
            case BistroBuilderWaiterGesture.PresentBill: return Bill;
            case BistroBuilderWaiterGesture.CollectPayment: return Pay;
            case BistroBuilderWaiterGesture.PourWater: return Water;
            case BistroBuilderWaiterGesture.PourWine: return Wine;
            case BistroBuilderWaiterGesture.ClearTable: return Wipe;
            case BistroBuilderWaiterGesture.Pickup: return Pickup;
            case BistroBuilderWaiterGesture.Unload:
            case BistroBuilderWaiterGesture.Serve: return Serve;
            case BistroBuilderWaiterGesture.TakeTray:
            case BistroBuilderWaiterGesture.StowTray: return Tray;
            default: return null;
        }
    }
}
