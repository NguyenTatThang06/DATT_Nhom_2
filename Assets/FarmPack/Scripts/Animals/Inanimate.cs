using Assets.FarmPack.Scripts.Tweens;
using UnityEngine;

namespace Assets.FarmPack.Scripts.Animals
{
    public class Inanimate : Creature
    {
        public ParticleSystem HitParticles;

        /// <summary>
        /// Play scale spring animation.
        /// </summary>
        public override void Spring()
        {
            ScaleSpring.Begin(this, 1f, 1.05f, 40, 2);
            HitParticles.Play();
        }
    }
}