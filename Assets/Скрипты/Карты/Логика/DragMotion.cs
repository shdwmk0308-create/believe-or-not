using System;
using System.Collections.Generic;

namespace LieGame.Core
{
    public enum DropOutcome
    {
        Return,
        Stage,
        Reject,
        Keep,
        Unstage
    }

    public static class CardDrop
    {
        public static DropOutcome Resolve(bool wasStaged, bool isOverZone, int stagedCount, int maxStaged)
        {
            if (wasStaged)
            {
                return isOverZone ? DropOutcome.Keep : DropOutcome.Unstage;
            }
            if (!isOverZone)
            {
                return DropOutcome.Return;
            }
            return stagedCount < maxStaged ? DropOutcome.Stage : DropOutcome.Reject;
        }

        public static void MoveAmong<T>(List<T> items, T item, int targetIndex, Predicate<T> isAmong) where T : class
        {
            List<T> others = new List<T>();
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != item && isAmong(items[i]))
                {
                    others.Add(items[i]);
                }
            }
            items.Remove(item);
            if (others.Count == 0)
            {
                items.Add(item);
            }
            else if (targetIndex < others.Count)
            {
                items.Insert(items.IndexOf(others[targetIndex]), item);
            }
            else
            {
                items.Insert(items.IndexOf(others[others.Count - 1]) + 1, item);
            }
        }

        public static int InsertIndex(float x, float[] stagedX, int stagedCount)
        {
            if (stagedX == null)
            {
                return 0;
            }
            int count = Math.Min(stagedCount, stagedX.Length);
            int index = 0;
            for (int i = 0; i < count; i++)
            {
                if (stagedX[i] < x)
                {
                    index = i + 1;
                }
            }
            return index;
        }
    }

    public sealed class DragMotion
    {
        private readonly float followSharpness;
        private readonly float swayPerSpeed;
        private readonly float maxSway;
        private readonly float swaySharpness;

        public DragMotion(float followSharpness, float swayPerSpeed, float maxSway, float swaySharpness)
        {
            this.followSharpness = Math.Max(0f, followSharpness);
            this.swayPerSpeed = swayPerSpeed;
            this.maxSway = Math.Max(0f, maxSway);
            this.swaySharpness = Math.Max(0f, swaySharpness);
        }

        public float X { get; private set; }
        public float Y { get; private set; }
        public float VelocityX { get; private set; }
        public float VelocityY { get; private set; }
        public float Sway { get; private set; }

        public void Reset(float x, float y)
        {
            X = x;
            Y = y;
            VelocityX = 0f;
            VelocityY = 0f;
            Sway = 0f;
        }

        public void Update(float targetX, float targetY, float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }
            float t = 1f - (float)Math.Exp(-followSharpness * deltaTime);
            float nextX = X + (targetX - X) * t;
            float nextY = Y + (targetY - Y) * t;
            VelocityX = (nextX - X) / deltaTime;
            VelocityY = (nextY - Y) / deltaTime;
            X = nextX;
            Y = nextY;
            float swayTarget = Clamp(-VelocityX * swayPerSpeed, -maxSway, maxSway);
            float blend = 1f - (float)Math.Exp(-swaySharpness * deltaTime);
            Sway += (swayTarget - Sway) * blend;
        }

        private static float Clamp(float value, float min, float max)
        {
            return value < min ? min : value > max ? max : value;
        }
    }
}
