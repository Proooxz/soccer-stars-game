using SoccerStars.Ball;
using SoccerStars.Core;
using UnityEngine;

namespace SoccerStars.Match
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class GoalTrigger2D : MonoBehaviour
    {
        [Tooltip("Time defending this net. When the ball enters, the opposite team scores.")]
        public TeamSide defendingTeam;

        [Tooltip("Quanto a bola precisa passar para dentro do gol antes de contar.")]
        public float scoreDepth = 0.8f;

        Collider2D _goalArea;
        bool _armed = true;

        void Awake()
        {
            _goalArea = GetComponent<Collider2D>();
            _goalArea.isTrigger = true;
            scoreDepth = Mathf.Max(scoreDepth, 0.8f);
        }

        void Reset()
        {
            var c = GetComponent<Collider2D>();
            c.isTrigger = true;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            TryRegisterGoal(other);
        }

        void OnTriggerStay2D(Collider2D other)
        {
            TryRegisterGoal(other);
        }

        void OnTriggerExit2D(Collider2D other)
        {
            var ball = other.GetComponent<Ball2D>() ?? other.attachedRigidbody?.GetComponent<Ball2D>();
            if (ball != null)
                _armed = true;
        }

        public void Arm()
        {
            _armed = true;
        }

        void TryRegisterGoal(Collider2D other)
        {
            if (!_armed)
                return;

            var ball = other.GetComponent<Ball2D>() ?? other.attachedRigidbody?.GetComponent<Ball2D>();
            if (ball == null)
                return;
            if (MatchController.Instance == null)
                return;

            if (_goalArea == null)
                _goalArea = GetComponent<Collider2D>();

            var centerX = ball.Body != null ? ball.Body.position.x : ball.transform.position.x;
            var goalX = _goalArea.bounds.center.x;
            var fullyInside = defendingTeam == TeamSide.Right
                ? centerX >= goalX + scoreDepth
                : centerX <= goalX - scoreDepth;
            if (!fullyInside)
                return;

            _armed = false;
            if (!MatchController.Instance.RegisterGoal(defendingTeam.Opponent()))
                _armed = true;
        }
    }
}
