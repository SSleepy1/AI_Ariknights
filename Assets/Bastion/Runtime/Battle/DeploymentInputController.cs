using System;
using Bastion.Core.Grid;
using Bastion.Gameplay.Battle;
using UnityEngine;
using UnityEngine.UI;

namespace Bastion.Runtime.Battle
{
    public sealed class DeploymentInputController : MonoBehaviour
    {
        private const float ArrowOffset = 64f;

        [SerializeField] private Button tileButton;
        [SerializeField] private Button[] directionButtons;
        [SerializeField] private Camera battleCamera;
        [SerializeField] private Transform deploymentTile;
        [SerializeField] private GameObject highlight;
        [SerializeField] private GameObject[] rangePreviews;

        private BattleSession _session;

        public void Bind(BattleSession session, Camera camera = null, Transform tile = null)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            if (camera != null) battleCamera = camera;
            if (tile != null) deploymentTile = tile;
            HideAll();
        }

        public void Unbind()
        {
            _session = null;
            HideAll();
        }

        public void BeginPlacement()
        {
            if (_session == null || _session.State.Pathfinder.IsDeployed)
                return;

            HideAll();
            Vector3 screenPosition = battleCamera.WorldToScreenPoint(deploymentTile.position);
            tileButton.transform.position = screenPosition;
            tileButton.gameObject.SetActive(true);
            highlight.transform.position = screenPosition;
            highlight.SetActive(true);
        }

        private void OnEnable()
        {
            tileButton.onClick.AddListener(ShowDirections);
            directionButtons[(int)GridDirection.North].onClick.AddListener(ChooseNorth);
            directionButtons[(int)GridDirection.East].onClick.AddListener(ChooseEast);
            directionButtons[(int)GridDirection.South].onClick.AddListener(ChooseSouth);
            directionButtons[(int)GridDirection.West].onClick.AddListener(ChooseWest);
        }

        private void Update()
        {
            if (_session != null && _session.State.Pathfinder.IsDeployed)
                HideAll();
        }

        private void OnDisable()
        {
            tileButton.onClick.RemoveListener(ShowDirections);
            directionButtons[(int)GridDirection.North].onClick.RemoveListener(ChooseNorth);
            directionButtons[(int)GridDirection.East].onClick.RemoveListener(ChooseEast);
            directionButtons[(int)GridDirection.South].onClick.RemoveListener(ChooseSouth);
            directionButtons[(int)GridDirection.West].onClick.RemoveListener(ChooseWest);
            HideAll();
        }

        private void ShowDirections()
        {
            Vector3 center = tileButton.transform.position;
            directionButtons[(int)GridDirection.North].transform.position = center + Vector3.up * ArrowOffset;
            directionButtons[(int)GridDirection.East].transform.position = center + Vector3.right * ArrowOffset;
            directionButtons[(int)GridDirection.South].transform.position = center + Vector3.down * ArrowOffset;
            directionButtons[(int)GridDirection.West].transform.position = center + Vector3.left * ArrowOffset;
            for (int index = 0; index < directionButtons.Length; index++)
                directionButtons[index].gameObject.SetActive(true);
        }

        private void ChooseNorth() => ChooseDirection(GridDirection.North);
        private void ChooseEast() => ChooseDirection(GridDirection.East);
        private void ChooseSouth() => ChooseDirection(GridDirection.South);
        private void ChooseWest() => ChooseDirection(GridDirection.West);

        private void ChooseDirection(GridDirection direction)
        {
            if (_session == null || !_session.TryQueueDeploy(_session.Rules.DeploymentCell, direction))
                return;

            GridCoord[] cells = _session.Rules.AttackRange.GetCells(_session.Rules.DeploymentCell, direction);
            for (int index = 0; index < rangePreviews.Length; index++)
            {
                var center = BattleGrid.GetWorldCenter(cells[index]);
                rangePreviews[index].transform.position = battleCamera.WorldToScreenPoint(
                    new Vector3(center.X, deploymentTile.position.y, center.Y));
                rangePreviews[index].SetActive(true);
            }
        }

        private void HideAll()
        {
            if (tileButton != null) tileButton.gameObject.SetActive(false);
            if (highlight != null) highlight.SetActive(false);
            if (directionButtons != null)
                for (int index = 0; index < directionButtons.Length; index++)
                    if (directionButtons[index] != null) directionButtons[index].gameObject.SetActive(false);
            if (rangePreviews != null)
                for (int index = 0; index < rangePreviews.Length; index++)
                    if (rangePreviews[index] != null) rangePreviews[index].SetActive(false);
        }
    }
}
