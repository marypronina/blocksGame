using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    public enum FigureMoveDirection
    {
        Down,
        Left,
        Right,
    }

    public class FigureConstructor : IDisposable
    {
        private List<GameObject> _cubes = new();
        private List<GameObject> _activeCubes = new();

        public GameObject CreateCube(int x, int y, GameObject cubePrefab)
        {
            Vector3 position = new Vector3(x, y, 0);
            var cube = GameObject.Instantiate(cubePrefab, position, Quaternion.identity);
            cube.name = $"Figure_{x}_{y}";

            _cubes.Add(cube);
            _activeCubes.Add(cube);

            return cube;
        }

        public List<GameObject> GetActiveCubes()
        {
            return _activeCubes;
        }

        public void ClearActiveCubes()
        {
            _activeCubes.Clear();
        }

        public void MoveActiveCubes(FigureMoveDirection direction, Transform root)
        {
            if (_activeCubes == null || _activeCubes.Count == 0) return;
            switch (direction)
            {
                case FigureMoveDirection.Down:
                    root.transform.position = new Vector2(root.transform.position.x, root.transform.position.y - 1);
                    break;
                case FigureMoveDirection.Left:
                    root.transform.position = new Vector2(root.transform.position.x - 1, root.transform.position.y);
                    break;
                case FigureMoveDirection.Right:
                    root.transform.position = new Vector2(root.transform.position.x + 1, root.transform.position.y);
                    break;
                default:
                    return;
            }
        }

        public void Dispose()
        {
            foreach (var cube in _cubes)
            {
                GameObject.Destroy(cube);
            }
        }
    }
}