using MagnetMayhem.Core;

namespace MagnetMayhem.Gameplay
{
    public interface ICatchContext
    {
        IClump Clump { get; }
        IItemLifecycle Items { get; }
        IEventBus Events { get; }
    }

    public interface ICatchEffect
    {
        void OnCaught(Item item, ICatchContext context);
    }

    public sealed class AttachToClumpEffect : ICatchEffect
    {
        public void OnCaught(Item item, ICatchContext context)
        {
            context.Clump.Attach(item);
            context.Events.Publish(new ItemCaught { Position = item.Position, Kind = item.Definition.Kind });
        }
    }

    public sealed class KnockOffEffect : ICatchEffect
    {
        private readonly float _fraction;

        public KnockOffEffect(float fraction) => _fraction = fraction;

        public void OnCaught(Item item, ICatchContext context)
        {
            var position = item.Position;
            var lost = context.Clump.KnockOff(_fraction);
            context.Items.Despawn(item);
            context.Events.Publish(new HazardHit
            {
                Position = position,
                Kind = item.Definition.Kind,
                LostCount = lost
            });
        }
    }
}
