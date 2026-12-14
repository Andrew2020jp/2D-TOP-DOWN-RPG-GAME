using System;

namespace Cinderport
{
    // Walking direction comes from the mapped move action. A wall, a knockback
    // or a moving cursor must never choose the direction of the next frame.
    internal struct TravelerGait
    {
        enum Direction { Right, Left, Up, Down }
        Direction facing;
        float stride, holdUntil;

        public bool Vertical => facing == Direction.Up || facing == Direction.Down;
        public bool Up => facing == Direction.Up;
        public bool Left => facing == Direction.Left;
        public bool Walking { get; private set; }
        public int Step => (int)stride;

        public void Advance(float x, float y, float distance, float now)
        {
            bool moving = x * x + y * y > .0001f;
            if (moving)
            {
                // An equal diagonal (W+D, S+A, etc.) keeps the front/back view.
                // Stay in it until the stick moves clearly past the diagonal.
                bool vertical = Math.Abs(y) * (Vertical ? 1.18f : 1f) >= Math.Abs(x);
                var next = vertical ? (y > 0 ? Direction.Up : Direction.Down)
                                    : (x < 0 ? Direction.Left : Direction.Right);
                if (next != facing) stride = holdUntil = 0;
                facing = next;
            }

            // Use real distance for footfalls only. Between physics updates keep
            // the current foot down briefly, but stop on release or at a wall.
            if (moving && distance > .001f && distance < 1.5f)
            {
                stride = (stride + distance / (Vertical ? .34f : .38f)) % (Vertical ? 4 : 6);
                holdUntil = now + .055f;
            }
            Walking = moving && now < holdUntil;
            if (!Walking) stride = holdUntil = 0;
        }
    }
}
