using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using UniRx;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game
{
    public class FigureEntity : IDisposable
    {
        public struct Ctx
        {
            public GameObject CubePrefab;
            public IObservable<Unit> OnStep;
            public Func<List<Vector3>, FigureMoveDirection, bool> IsReachedBorders;
            public Func<List<Vector3>, bool> IsCollapsed;
            public IObservable<KeyCode> MoveFigure;
            public IObservable<Unit> RotateFigure;
            public Vector2Int FigureStartPosition;
            public ReactiveCommand<List<GameObject>> SettleFigure;
            public Func<UniTask> GameOver;
        }

        private Ctx _ctx;
        private FigureConstructor _figureConstructor;
        private List<List<Vector2Int>> _figures;
        private Transform _activeFigure;
        private CompositeDisposable _disposables = new CompositeDisposable();

        public FigureEntity(Ctx ctx)
        {
            _ctx = ctx;

            _figureConstructor = new FigureConstructor();
            SetupFigures();

            _ctx.MoveFigure.Subscribe(keyCode => 
            {
                var direction = keyCode == KeyCode.LeftArrow ? FigureMoveDirection.Left : FigureMoveDirection.Right;
                MoveFigure(direction);
            }
            ).AddTo(_disposables);

            _ctx.RotateFigure.Subscribe(_ =>
            {
                TryRotateFigure();
            });

            _ctx.OnStep.Subscribe(_ => MoveFigure(FigureMoveDirection.Down)).AddTo(_disposables);
        }

        public void CreateFigure()
        {
            _figureConstructor.ClearActiveCubes();

            var figureRoot = new GameObject("Figure").transform;
            var chosenFigure = _figures[Random.Range(0, _figures.Count)];
            _activeFigure = figureRoot;
            
            var position = _ctx.FigureStartPosition;
            figureRoot.position = new Vector3(position.x + chosenFigure[0].x, position.y + chosenFigure[0].y, 0);
            foreach (var cubePosition in chosenFigure)
            {
                var cube = _figureConstructor.CreateCube(position.x + cubePosition.x, position.y + cubePosition.y, _ctx.CubePrefab);
                cube.transform.SetParent(figureRoot);
            }

            var cubes = _figureConstructor.GetActiveCubes();
            var positions = cubes.Select(cube => new Vector3(cube.transform.position.x, cube.transform.position.y, cube.transform.position.z)).ToList();
            var isCollapsed = _ctx.IsCollapsed(positions);
            if (isCollapsed) _ctx.GameOver();
        }

        private void FinishFigureFalling()
        {
            var cubes = _figureConstructor.GetActiveCubes();
            _ctx.SettleFigure.Execute(cubes);

            CreateFigure();
        }

        private void MoveFigure(FigureMoveDirection direction)
        {
            var cubes = _figureConstructor.GetActiveCubes();
            var positions = cubes.Select(cube => new Vector3(cube.transform.position.x, cube.transform.position.y, cube.transform.position.z)).ToList();
            var isReachedBorders = _ctx.IsReachedBorders(positions, direction);
            if (isReachedBorders) 
            {
                if (direction == FigureMoveDirection.Down) FinishFigureFalling();
                return;
            }

            _figureConstructor.MoveActiveCubes(direction, _activeFigure);
        }

        private void TryRotateFigure()
        {
            _activeFigure.transform.Rotate(0, 0, -90);

            var cubes = _figureConstructor.GetActiveCubes();
            var positions = cubes.Select(cube => new Vector3(cube.transform.position.x, cube.transform.position.y, cube.transform.position.z)).ToList();
            
            var isCollapsed = _ctx.IsCollapsed(positions);
            if (isCollapsed) _activeFigure.transform.Rotate(0, 0, 90);
        }

        private void SetupFigures()
        {
            var oFigure = new List<Vector2Int> {
                new Vector2Int(0, 0),
                new Vector2Int(0, 1),
                new Vector2Int(1, 0),
                new Vector2Int(1, 1)
            };
            var iFigure = new List<Vector2Int> {
                new Vector2Int(0, 0),
                new Vector2Int(0, 1),
                new Vector2Int(0, 2),
                new Vector2Int(0, 3)
            };
            var sFigure = new List<Vector2Int> {
                new Vector2Int(0, 0),
                new Vector2Int(1, 0),
                new Vector2Int(1, 1),
                new Vector2Int(2, 1)
            };
            var zFigure = new List<Vector2Int> {
                new Vector2Int(0, 1),
                new Vector2Int(1, 0),
                new Vector2Int(1, 1),
                new Vector2Int(2, 0)
            };
            var lFigure = new List<Vector2Int> {
                new Vector2Int(0, 0),
                new Vector2Int(0, 1),
                new Vector2Int(0, 2),
                new Vector2Int(1, 0)
            };
            var jFigure = new List<Vector2Int> {
                new Vector2Int(0, 0),
                new Vector2Int(1, 0),
                new Vector2Int(1, 1),
                new Vector2Int(1, 2)
            };
            var tFigure = new List<Vector2Int> {
                new Vector2Int(0, 1),
                new Vector2Int(1, 0),
                new Vector2Int(1, 1),
                new Vector2Int(2, 1)
            };

            _figures = new() {
                oFigure,
                iFigure,
                sFigure,
                zFigure,
                lFigure,
                jFigure,
                tFigure
            };
        }

        public void Dispose()
        {
            _disposables.Dispose();
            _figureConstructor.Dispose();
        }
    }
}