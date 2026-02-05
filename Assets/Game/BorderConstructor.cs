using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    public class BorderConstructor : IDisposable
    {
        private List<GameObject> _borderCubes = new();

        public void CreateCube(int x, int y, GameObject cubePrefab)
        {
            Vector3 position = new Vector3(x, y, 0);
            var cube = GameObject.Instantiate(cubePrefab, position, Quaternion.identity);
            _borderCubes.Add(cube);
            cube.name = $"Wall_{x}_{y}";
        }

        public void Dispose()
        {
            foreach (var cube in _borderCubes)
            {
                GameObject.Destroy(cube);
            }
        }
    }
}