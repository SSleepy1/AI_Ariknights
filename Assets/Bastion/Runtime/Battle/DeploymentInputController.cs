using System;
using Bastion.Core.Grid;
using Bastion.Gameplay.Battle;
using UnityEngine;
using UnityEngine.EventSystems;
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
        private bool _interactionEnabled;

        public bool IsConfigured => tileButton != null && battleCamera != null && deploymentTile != null &&
            highlight != null && directionButtons != null && directionButtons.Length == 4 &&
            Array.TrueForAll(directionButtons, button => button != null) &&
            rangePreviews != null && rangePreviews.Length == 2 &&
            Array.TrueForAll(rangePreviews, preview => preview != null);
        public bool IsInteractionEnabled => _interactionEnabled;

        public void Bind(BattleSession session, Camera camera = null, Transform tile = null)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            if (camera != null) battleCamera = camera;
            if (tile != null) deploymentTile = tile;
            _interactionEnabled = true;
            HideAll();
        }

        public void Unbind()
        {
            _session = null;
            _interactionEnabled = false;
            HideAll();
        }

        public void SetInteractionEnabled(bool enabled)
        {
            _interactionEnabled = enabled;
            if (!enabled)
                HideAll();
        }

        public void CancelPlacement() => HideAll();

        public void BeginPlacement()
        {
            if (!_interactionEnabled || _session == null || _session.State.Outcome != BattleOutcome.Running ||
                _session.State.Pathfinder.IsDeployed)
            {
                HideAll();
                return;
            }

            HideAll();
            ProjectPlacement();
            tileButton.gameObject.SetActive(true);
            highlight.SetActive(true);
        }

        private void OnEnable()
        {
            if (!IsConfigured)
                return;

            tileButton.onClick.AddListener(ShowDirections);
            for (int index = 0; index < directionButtons.Length; index++)
                (directionButtons[index].GetComponent<DirectionHover>() ??
                    directionButtons[index].gameObject.AddComponent<DirectionHover>())
                    .Bind(this, (GridDirection)index);
            directionButtons[(int)GridDirection.North].onClick.AddListener(ChooseNorth);
            directionButtons[(int)GridDirection.East].onClick.AddListener(ChooseEast);
            directionButtons[(int)GridDirection.South].onClick.AddListener(ChooseSouth);
            directionButtons[(int)GridDirection.West].onClick.AddListener(ChooseWest);
        }

        private void Update()
        {
            if (!IsConfigured)
                return;

            if (!_interactionEnabled || _session == null || _session.State.Outcome != BattleOutcome.Running ||
                _session.State.Pathfinder.IsDeployed)
                HideAll();
            else if (tileButton.gameObject.activeSelf)
                ProjectPlacement();
        }

        private void OnDisable()
        {
            if (!IsConfigured)
                return;

            tileButton.onClick.RemoveListener(ShowDirections);
            directionButtons[(int)GridDirection.North].onClick.RemoveListener(ChooseNorth);
            directionButtons[(int)GridDirection.East].onClick.RemoveListener(ChooseEast);
            directionButtons[(int)GridDirection.South].onClick.RemoveListener(ChooseSouth);
            directionButtons[(int)GridDirection.West].onClick.RemoveListener(ChooseWest);
            for (int index = 0; index < directionButtons.Length; index++)
                directionButtons[index].GetComponent<DirectionHover>()?.Unbind();
            HideAll();
        }

        private void ShowDirections()
        {
            if (!_interactionEnabled || _session == null ||
                _session.State.Outcome != BattleOutcome.Running ||
                _session.State.Pathfinder.IsDeployed)
            {
                HideAll();
                return;
            }

            for (int index = 0; index < directionButtons.Length; index++)
                directionButtons[index].gameObject.SetActive(true);
        }

        private void ProjectPlacement()
        {
            Vector3 center = battleCamera.WorldToScreenPoint(deploymentTile.position);
            tileButton.transform.position = center;
            highlight.transform.position = deploymentTile.position;
            directionButtons[(int)GridDirection.North].transform.position = center + Vector3.up * ArrowOffset;
            directionButtons[(int)GridDirection.East].transform.position = center + Vector3.right * ArrowOffset;
            directionButtons[(int)GridDirection.South].transform.position = center + Vector3.down * ArrowOffset;
            directionButtons[(int)GridDirection.West].transform.position = center + Vector3.left * ArrowOffset;
        }

        private void ChooseNorth() => ChooseDirection(GridDirection.North);
        private void ChooseEast() => ChooseDirection(GridDirection.East);
        private void ChooseSouth() => ChooseDirection(GridDirection.South);
        private void ChooseWest() => ChooseDirection(GridDirection.West);

        private void ChooseDirection(GridDirection direction)
        {
            if (!_interactionEnabled || _session == null ||
                !_session.TryQueueDeploy(_session.Rules.DeploymentCell, direction))
                return;

            ShowRange(direction);
        }

        internal void ShowRange(GridDirection direction)
        {
            if (!_interactionEnabled || _session == null ||
                _session.State.Outcome != BattleOutcome.Running)
                return;

            GridCoord[] cells = _session.Rules.AttackRange.GetCells(_session.Rules.DeploymentCell, direction);
            for (int index = 0; index < rangePreviews.Length; index++)
            {
                var center = BattleGrid.GetWorldCenter(cells[index]);
                rangePreviews[index].transform.position =
                    new Vector3(center.X, deploymentTile.position.y, center.Y);
                rangePreviews[index].SetActive(true);
            }
        }

        internal void HideRange()
        {
            for (int index = 0; index < rangePreviews.Length; index++)
                rangePreviews[index].SetActive(false);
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

    internal sealed class DirectionHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private DeploymentInputController _controller;
        private GridDirection _direction;

        internal void Bind(DeploymentInputController controller, GridDirection direction)
        {
            _controller = controller;
            _direction = direction;
        }

        internal void Unbind() => _controller = null;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_controller != null && _controller.IsInteractionEnabled)
                _controller.ShowRange(_direction);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_controller != null && _controller.IsInteractionEnabled)
                _controller.HideRange();
        }
    }
}
