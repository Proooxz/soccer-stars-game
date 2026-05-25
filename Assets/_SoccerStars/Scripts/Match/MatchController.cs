using System.Collections;
using SoccerStars.Core;
using SoccerStars.Players;
using SoccerStars.Ball;
using UnityEngine;

namespace SoccerStars.Match
{
    public sealed class MatchController : MonoBehaviour
    {
        public static MatchController Instance { get; private set; }
        const float MatchSeconds = 120f;
        const int TargetScore = 7;

        [Header("Timing")]
        [Min(5f)] public float matchDurationSeconds = 120f;
        [Min(0.1f)] public float postGoalPauseSeconds = 1.25f;
        [Min(0f)] public float goalBallSettleSeconds = 0f;

        [Header("Rules")]
        [Min(1)] public int winningScore = 7;

        [Header("Spawns (world space) — meio-campo no relvado (estilo Soccer Heads)")]
        public Vector2 ballSpawn = new(0f, -2.72f);
        public Vector2 leftPlayerSpawn = new(-3.6f, -1.08f);
        public Vector2 rightPlayerSpawn = new(3.6f, -1.08f);

        [Header("References")]
        public Ball2D ball;
        public PlayerController2D leftPlayer;
        public PlayerController2D rightPlayer;

        public int ScoreLeft { get; private set; }
        public int ScoreRight { get; private set; }
        public float TimeRemaining { get; private set; }
        public bool IsPlaying { get; private set; }

        public event System.Action<int, int> OnScoreChanged;
        public event System.Action<float> OnTimeChanged;
        public event System.Action<TeamSide?> OnMatchEnded;

        Coroutine _goalPauseRoutine;
        Vector2 _kickoffBallSpawn;
        Vector2 _kickoffLeftPlayerSpawn;
        Vector2 _kickoffRightPlayerSpawn;
        bool _kickoffSpawnsReady;

        void Awake()
        {
            SoccerStarsLayout2D.WidenGroundIfNeeded(transform);
            Instance = this;
            matchDurationSeconds = MatchSeconds;
            winningScore = TargetScore;
            TimeRemaining = matchDurationSeconds;
            goalBallSettleSeconds = 0f;
            ConfigurePlayerBounds();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Start()
        {
            IsPlaying = true;
            CalibrateKickoffSpawns();
            ConfigureHeadOnlyContacts();
            ResetActorsToKickoff();
        }

        void Update()
        {
            if (!IsPlaying)
                return;
            TimeRemaining -= Time.deltaTime;
            OnTimeChanged?.Invoke(TimeRemaining);
            if (TimeRemaining <= 0f)
            {
                TimeRemaining = 0f;
                EndMatch();
            }
        }

        public bool RegisterGoal(TeamSide scoringTeam)
        {
            if (!IsPlaying || _goalPauseRoutine != null)
                return false;

            SetPlayersFrozen(true);

            if (scoringTeam == TeamSide.Left)
                ScoreLeft++;
            else
                ScoreRight++;
            OnScoreChanged?.Invoke(ScoreLeft, ScoreRight);

            if (ScoreLeft >= winningScore || ScoreRight >= winningScore)
            {
                EndMatch();
                return true;
            }

            ResetActorsToKickoff();
            _goalPauseRoutine = StartCoroutine(ReleaseAfterGoalPause());
            return true;
        }

        IEnumerator ReleaseAfterGoalPause()
        {
            yield return new WaitForSeconds(postGoalPauseSeconds);
            if (!IsPlaying)
                yield break;
            SetPlayersFrozen(false);
            _goalPauseRoutine = null;
        }

        void EndMatch()
        {
            if (!IsPlaying)
                return;
            IsPlaying = false;
            if (_goalPauseRoutine != null)
            {
                StopCoroutine(_goalPauseRoutine);
                _goalPauseRoutine = null;
            }
            SetPlayersFrozen(true);
            if (ball != null)
                ball.FreezeInPlace();
            TeamSide? winner = ScoreLeft == ScoreRight ? null : (ScoreLeft > ScoreRight ? TeamSide.Left : TeamSide.Right);
            OnMatchEnded?.Invoke(winner);
        }

        void CalibrateKickoffSpawns()
        {
            SoccerStarsLayout2D.SyncFieldBoundaries(transform);
            ConfigurePlayerBounds();
            SoccerStarsLayout2D.SnapBallAndPlayersToGround(transform, this);

            _kickoffBallSpawn = ballSpawn;
            _kickoffBallSpawn.x = 0f;
            _kickoffLeftPlayerSpawn = leftPlayerSpawn;
            _kickoffLeftPlayerSpawn.x = -3.6f;
            _kickoffRightPlayerSpawn = rightPlayerSpawn;
            _kickoffRightPlayerSpawn.x = 3.6f;
            _kickoffSpawnsReady = true;
        }

        void ResetActorsToKickoff()
        {
            if (!_kickoffSpawnsReady)
                CalibrateKickoffSpawns();

            ConfigureHeadOnlyContacts();
            if (ball != null)
                ball.ResetBall(_kickoffBallSpawn, clearVelocity: true);
            if (leftPlayer != null)
                leftPlayer.TeleportTo(_kickoffLeftPlayerSpawn);
            if (rightPlayer != null)
                rightPlayer.TeleportTo(_kickoffRightPlayerSpawn);

            ArmGoalTriggers();
            Physics2D.SyncTransforms();
        }

        void ArmGoalTriggers()
        {
            foreach (var goal in GetComponentsInChildren<GoalTrigger2D>(true))
                goal.Arm();
        }

        void ConfigurePlayerBounds()
        {
            var bounds = SoccerStarsLayout2D.PlayerHorizontalBounds(transform);
            if (leftPlayer != null)
                leftPlayer.SetHorizontalBounds(bounds.x, bounds.y);
            if (rightPlayer != null)
                rightPlayer.SetHorizontalBounds(bounds.x, bounds.y);
        }

        void ConfigureHeadOnlyContacts()
        {
            if (ball == null)
                return;
            if (leftPlayer != null)
                leftPlayer.ConfigureHeadOnlyBallContact(ball);
            if (rightPlayer != null)
                rightPlayer.ConfigureHeadOnlyBallContact(ball);
        }

        void SetPlayersFrozen(bool frozen)
        {
            if (leftPlayer != null)
                leftPlayer.SetFrozen(frozen);
            if (rightPlayer != null)
                rightPlayer.SetFrozen(frozen);
        }

        public void RestartMatch()
        {
            StopAllCoroutines();
            _goalPauseRoutine = null;
            ScoreLeft = 0;
            ScoreRight = 0;
            matchDurationSeconds = MatchSeconds;
            winningScore = TargetScore;
            TimeRemaining = matchDurationSeconds;
            IsPlaying = true;
            OnScoreChanged?.Invoke(ScoreLeft, ScoreRight);
            OnTimeChanged?.Invoke(TimeRemaining);
            CalibrateKickoffSpawns();
            ResetActorsToKickoff();
            SetPlayersFrozen(false);
        }
    }
}
