using System;
using System.Collections.Generic;
using System.Linq;
using Assets.FarmPack.Scripts.Tweens;
using UnityEngine;

namespace Assets.FarmPack.Scripts.Animals
{
    /// <summary>
    /// The main script to control monsters.
    /// </summary>
    public class Creature : MonoBehaviour
    {
        public SpriteRenderer Head;
        public SpriteRenderer Jaw;
        public List<Sprite> HeadSprites;
        public List<Sprite> JawSprites;
        public Animator Animator;
        public bool Variations;
        public event Action<string> OnEvent = eventName => { };

        /// <summary>
        /// Called on Awake.
        /// </summary>
        public void Awake()
        {
            //GetComponent<LayerManager>().SetSortingGroupOrder((int) -transform.localPosition.y);

            var stateHandler = Animator.GetBehaviours<StateHandler>().SingleOrDefault(i => i.Name == "Death");

            if (stateHandler)
            {
                stateHandler.StateExit.AddListener(() => SetHead(0));
            }

            Animator.keepAnimatorStateOnDisable = true;
            //Animator.keepAnimatorControllerStateOnDisable = true;
        }

        /// <summary>
        /// Set animation parameter State to control transitions. Play different state animations (except Attack).
        /// </summary>
        public void SetState(CreatureState state)
        {
            Animator.SetInteger("State", (int) state);
        }

        /// <summary>
        /// Play Attack animation.
        /// </summary>
        public void Attack()
        {
            Animator.SetTrigger("Attack");
        }

        /// <summary>
        /// Play alternative Attack animation.
        /// </summary>
        public void AttackAlt()
        {
            Animator.SetTrigger("AttackAlt");
        }

        /// <summary>
        /// Play scale spring animation.
        /// </summary>
        public virtual void Spring()
        {
            ScaleSpring.Begin(this, 1f, 1.1f, 40, 2);
        }

        // Play Die animation.
        public void Die()
        {
            SetState(CreatureState.Death);
        }

        /// <summary>
        /// Called from animation. Can be used by the game to handle animation events.
        /// </summary>
        public void Event(string eventName)
        {
            OnEvent(eventName);
        }

        /// <summary>
        /// Called from animation.
        /// </summary>
        public void SetHead(int index)
        {
            if (index < HeadSprites.Count)
            {
                Head.sprite = HeadSprites[index];
            }

            if (index < JawSprites.Count)
            {
                Jaw.sprite = JawSprites[index];
            }
        }
    }
}