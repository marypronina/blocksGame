using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UniRx;
using UnityEngine;

namespace Game
{
    public class Entity : IDisposable
    {
        public struct Ctx
        {
            public int FieldWidth;
            public int FieldHeight;
            public GameObject BorderPrefab;
            public IObservable<Unit> OnStep;
            public IObservable<KeyCode> MoveFigure;
            public IObservable<Unit> RotateFigure;
            public Func<UniTask> GameOver;
            public Action SetNormalTickDuration;
        }

        private struct GridCell
        {
            public bool IsLocked;
            public GameObject CubePrefab;
        }

        private Ctx _ctx;
        private BorderConstructor _borderConstructor;
        private FigureEntity _figure;
        private GridCell[,] _gameField;
        private ReactiveCommand<List<GameObject>> _settleFigure;
        private CompositeDisposable _disposables = new CompositeDisposable();
        private List<IDisposable> _subscrs;

        public Entity (Ctx ctx)
        {
            _ctx = ctx;
        }
 
        public void Init()
        {
            _subscrs = new List<IDisposable>();
            _gameField = new GridCell[_ctx.FieldWidth + 5, _ctx.FieldHeight + 5];
            for (var x = 0; x < _ctx.FieldWidth + 5; x++)
            {
                for (var y = 0; y < _ctx.FieldHeight + 5; y++)
                {
                    _gameField[x, y].IsLocked = false;
                }
            }

            _borderConstructor = new BorderConstructor();
            CreateBorders();

            _settleFigure = new ReactiveCommand<List<GameObject>>();
            _settleFigure.Subscribe(SettleFigure).AddTo(_disposables);

            var figureStartPosition = new Vector2Int((_ctx.FieldWidth - 2) / 2, _ctx.FieldHeight - 2);
            var figureCtx = new FigureEntity.Ctx { 
                CubePrefab = _ctx.BorderPrefab,
                OnStep = _ctx.OnStep,
                IsReachedBorders = CheckIsReachedBorders,
                IsCollapsed = CheckIsCollapsed,
                MoveFigure = _ctx.MoveFigure,
                RotateFigure = _ctx.RotateFigure,
                FigureStartPosition = figureStartPosition,
                SettleFigure = _settleFigure,
                GameOver = _ctx.GameOver,
            };
            _figure = new FigureEntity(figureCtx);
            StartGame();
        }

        private void CreateBorders()
        {
            for (int x = 0; x < _ctx.FieldWidth; x++)
            {
                _borderConstructor.CreateCube(x, 0, _ctx.BorderPrefab);
                _gameField[x, 0].IsLocked = true;
            }

            for (int y = 1; y < _ctx.FieldHeight; y++)
            {
                _borderConstructor.CreateCube(0, y, _ctx.BorderPrefab);
                _gameField[0, y].IsLocked = true;
            }

            for (int y = 1; y < _ctx.FieldHeight; y++)
            {
                _borderConstructor.CreateCube(_ctx.FieldWidth - 1, y, _ctx.BorderPrefab);
                _gameField[_ctx.FieldWidth - 1, y].IsLocked = true;
            }
        }

        private void StartGame()
        {
            _figure.CreateFigure();
        }

        private bool CheckIsReachedBorders(List<Vector3> figurePositions, FigureMoveDirection direction)
        {
            foreach (var position in figurePositions)
            {
                var x = Convert.ToInt32(position.x);
                var y = Convert.ToInt32(position.y);
                if (direction == FigureMoveDirection.Left && _gameField[x - 1, y].IsLocked) return true;
                if (direction == FigureMoveDirection.Right && _gameField[x + 1, y].IsLocked) return true;
                if (direction == FigureMoveDirection.Down && _gameField[x, y - 1].IsLocked) return true;
            }

            return false;
        }

        private bool CheckIsCollapsed(List<Vector3> positions)
        {
            foreach (var position in positions)
            {
                var x = Convert.ToInt32(position.x);
                var y = Convert.ToInt32(position.y);
                if (x < 1 || x >= _ctx.FieldWidth - 1) return true;
                if (y < 1 || y >= _ctx.FieldHeight + 4) return true;
                if (_gameField[x, y].IsLocked) return true;
            }

            return false;
        }

        private void SettleFigure(List<GameObject> cubes)
        {
            foreach (var cube in cubes)
            {
                var x = Convert.ToInt32(cube.transform.position.x);
                var y = Convert.ToInt32(cube.transform.position.y);
                _gameField[x, y].IsLocked = true;
                _gameField[x, y].CubePrefab = cube;
            }

            CheckForDestroy();
        }

        private void CheckForDestroy()
        {
            var destroyedRows = new List<int>();
            for (var y = 1; y < _ctx.FieldHeight; y++)
            {
                var isFullRow = true;
                for (var x = 1; x < _ctx.FieldWidth - 1; x++)
                {
                    if (!_gameField[x, y].IsLocked)
                    {
                        isFullRow = false;
                        break;
                    }
                }
                if (isFullRow) 
                {
                    DestoyRow(y);
                    if (destroyedRows.Count == 0 || destroyedRows[destroyedRows.Count - 1] != y - 1) destroyedRows.Add(y);
                    else destroyedRows[destroyedRows.Count - 1] = y;
                }
            }

            destroyedRows.Reverse();
            foreach (var rowY in destroyedRows)
            {
                if (rowY >= 0)
                {
                    _ctx.SetNormalTickDuration();
                    _subscrs.Add(_ctx.OnStep.Subscribe(_ => DropCubes(rowY + 1)).AddTo(_disposables));
                }
            }
        }

        private void DestoyRow(int y)
        {
            for (var x = 1; x < _ctx.FieldWidth - 1; x++)
            {
                _gameField[x, y].IsLocked = false;
                GameObject.Destroy(_gameField[x, y].CubePrefab);
            }
        }

        private void DropCubes(int lowerY)
        {
            List<GameObject> lowerRowCubes = new List<GameObject>();
            for (var x = 1; x < _ctx.FieldWidth - 1; x++)
            {
                if (_gameField[x, lowerY].IsLocked) lowerRowCubes.Add(_gameField[x, lowerY].CubePrefab);
            }
            if (lowerRowCubes.Count == 0) return;

            bool canMoveDown = true;
            int currentY = lowerY;
            while (canMoveDown)
            {
                foreach (var cube in lowerRowCubes)
                {
                    var x = Convert.ToInt32(cube.transform.position.x);
                    if (_gameField[x, currentY - 1].IsLocked)
                    {
                        canMoveDown = false;
                        break;
                    }
                }
                if (canMoveDown) currentY--;
            }

            var dropDistance = lowerY - currentY;

            for (var y = lowerY; y < _ctx.FieldHeight; y++)
            {
                for (var x = 1; x < _ctx.FieldWidth - 1; x++)
                {
                    if (_gameField[x, y].IsLocked)
                    {
                        _gameField[x, y].IsLocked = false;
                        _gameField[x, y - dropDistance].IsLocked = true;

                        var z = _gameField[x, y].CubePrefab.transform.position.z;
                        _gameField[x, y].CubePrefab.transform.position = new Vector3(x, y - dropDistance, z);
                        _gameField[x, y - dropDistance].CubePrefab = _gameField[x, y].CubePrefab;
                        _gameField[x, y].CubePrefab = null;
                    } 
                }
            }

            foreach (var subscr in _subscrs)
                subscr.Dispose();
        }

        public void Dispose()
        {
            _disposables.Dispose();

            _figure?.Dispose();
            _borderConstructor?.Dispose();
        }
    }
}