using UnityEngine;
using UniRx;
using TMPro;
using System.Collections;
using Cysharp.Threading.Tasks;

namespace Game
{
    public class EntryPoint : MonoBehaviour
    {        
        [Header("Настройка поля")]
        [SerializeField] private int _width;
        [SerializeField] private int _height;
        [SerializeField] private GameObject _cubePrefab;
        [SerializeField] private float _normalTickDuration;
        [SerializeField] private float _fastTickDuration;
        [SerializeField] private TMP_Text _gameOverText;

        private Entity _entity;
        private ReactiveCommand _onStep;
        private Coroutine _stepsCoroutine;
        private ReactiveCommand<KeyCode> _moveFigure;
        private ReactiveCommand _rotateFigure;
        private float _tickDuration;

        private void OnEnable() {
            Application.targetFrameRate = 30;
            
            if (_gameOverText) _gameOverText.enabled = false;
            _moveFigure = new ReactiveCommand<KeyCode>();
            _rotateFigure = new ReactiveCommand();
            _onStep = new ReactiveCommand();
            var entityCtx = new Entity.Ctx
            {
                FieldWidth = _width,
                FieldHeight = _height,
                BorderPrefab = _cubePrefab,
                OnStep = _onStep,
                MoveFigure = _moveFigure,
                RotateFigure = _rotateFigure,
                GameOver = GameOver,
                SetNormalTickDuration = SetTickDurationToNormal,
            };
            _entity = new Entity(entityCtx);
            _entity.Init();

            _tickDuration = _normalTickDuration;
            if (_stepsCoroutine != null) StopCoroutine(_stepsCoroutine);
            _stepsCoroutine = StartCoroutine(StepsProcess());
        }

        private void Update() {
            if (Input.GetKeyUp(KeyCode.LeftArrow)) _moveFigure.Execute(KeyCode.LeftArrow);
            if (Input.GetKeyUp(KeyCode.RightArrow)) _moveFigure.Execute(KeyCode.RightArrow);
            if (Input.GetKeyUp(KeyCode.UpArrow)) _rotateFigure.Execute();

            if (Input.GetKey(KeyCode.DownArrow))  _tickDuration = _fastTickDuration;
            else _tickDuration = _normalTickDuration;
        }

        private void SetTickDurationToNormal()
        {
            _tickDuration = _normalTickDuration;
        }

        private async UniTask GameOver()
        {
            StopAllCoroutines();
            _gameOverText.enabled = true;
            _gameOverText.gameObject.SetActive(true);
            await UniTask.Delay(5000);
            _gameOverText.gameObject.SetActive(false);
            this.enabled = false;
            this.enabled = true;
        }

        private IEnumerator StepsProcess()
        {
            while (enabled)
            {
                yield return new WaitForSeconds(_tickDuration);
                _onStep?.Execute();
            }
        }

        private void OnDisable() {
            StopAllCoroutines();
            _entity.Dispose();
        }
    }
}