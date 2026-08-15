using System;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Gameplay.Battle;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bastion.Runtime.Battle
{
    public sealed class DeploymentInputController : MonoBehaviour
    {
        private const float ArrowOffset = 64f;

        [SerializeField] private BattlefieldInputSurface battlefieldInputSurface;
        [SerializeField] private GameObject[] legalCellHints;
        [SerializeField] private Transform selectionRoot;
        [SerializeField] private Button[] directionButtons;
        [SerializeField] private Camera battleCamera;
        [SerializeField] private GameObject highlight;
        [SerializeField] private GameObject[] rangePreviews;
        [SerializeField] private Button tileButton;
        [SerializeField] private Transform deploymentTile;

        private BattleSession _session;
        private bool _interactionEnabled;
        private GridCoord? _selectedCell;
        private bool _placementActive;

        public bool IsConfigured => IsNewInputConfigured() || IsLegacyInputConfigured();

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
            if (!CanBeginPlacement())
            {
                HideAll();
                return;
            }

            HideAll();
            if (battlefieldInputSurface != null)
            {
                _placementActive = true;
                battlefieldInputSurface.gameObject.SetActive(true);
                for (int index = 0; index < legalCellHints.Length; index++)
                    legalCellHints[index].SetActive(true);
            }
            else
            {
                ProjectPlacement();
                tileButton.gameObject.SetActive(true);
                highlight.SetActive(true);
            }
        }

        private void OnEnable()
        {
            if (!IsConfigured)
                return;

            if (battlefieldInputSurface != null)
                battlefieldInputSurface.Bind(this);
            if (tileButton != null)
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

            if (!CanBeginPlacement())
                HideAll();
            else if (battlefieldInputSurface != null && _placementActive && _selectedCell.HasValue)
                ProjectSelectionControls();
            else if (tileButton != null && tileButton.gameObject.activeSelf)
                ProjectPlacement();
        }

        private void OnDisable()
        {
            if (!IsConfigured)
                return;

            if (battlefieldInputSurface != null)
                battlefieldInputSurface.Unbind();
            if (tileButton != null)
                tileButton.onClick.RemoveListener(ShowDirections);
            directionButtons[(int)GridDirection.North].onClick.RemoveListener(ChooseNorth);
            directionButtons[(int)GridDirection.East].onClick.RemoveListener(ChooseEast);
            directionButtons[(int)GridDirection.South].onClick.RemoveListener(ChooseSouth);
            directionButtons[(int)GridDirection.West].onClick.RemoveListener(ChooseWest);
            for (int index = 0; index < directionButtons.Length; index++)
                directionButtons[index].GetComponent<DirectionHover>()?.Unbind();
            HideAll();
        }

        internal bool TrySelectScreenPosition(Vector2 screenPosition)
        {
            if (!_placementActive || !CanBeginPlacement() || _session.HasPendingDeployment)
                return false;
            Ray ray = battleCamera.ScreenPointToRay(screenPosition);
            var plane = new Plane(Vector3.up, Vector3.zero);
            if (!plane.Raycast(ray, out float distance)) return false;
            Vector3 world = ray.GetPoint(distance);
            if (!_session.Rules.Map.Grid.TryGetCell(new Float2(world.x, world.z), out GridCoord cell) ||
                !_session.Rules.Map.IsPathfinderLegal(cell))
                return false;

            _selectedCell = cell;
            Float2 center = _session.Rules.Map.Grid.GetWorldCenter(cell);
            selectionRoot.position = new Vector3(center.X, selectionRoot.position.y, center.Y);
            highlight.transform.position = selectionRoot.position;
            highlight.SetActive(true);
            for (int index = 0; index < directionButtons.Length; index++)
                directionButtons[index].gameObject.SetActive(true);
            ProjectSelectionControls();
            return true;
        }

        private void ProjectSelectionControls()
        {
            Vector3 center = battleCamera.WorldToScreenPoint(selectionRoot.position);
            directionButtons[(int)GridDirection.North].transform.position =
                center + Vector3.up * ArrowOffset;
            directionButtons[(int)GridDirection.East].transform.position =
                center + Vector3.right * ArrowOffset;
            directionButtons[(int)GridDirection.South].transform.position =
                center + Vector3.down * ArrowOffset;
            directionButtons[(int)GridDirection.West].transform.position =
                center + Vector3.left * ArrowOffset;
        }

        private void ProjectPlacement()
        {
            Vector3 center = battleCamera.WorldToScreenPoint(deploymentTile.position);
            tileButton.transform.position = center;
            highlight.transform.position = deploymentTile.position;
            directionButtons[(int)GridDirection.North].transform.position =
                center + Vector3.up * ArrowOffset;
            directionButtons[(int)GridDirection.East].transform.position =
                center + Vector3.right * ArrowOffset;
            directionButtons[(int)GridDirection.South].transform.position =
                center + Vector3.down * ArrowOffset;
            directionButtons[(int)GridDirection.West].transform.position =
                center + Vector3.left * ArrowOffset;
        }

        private void ShowDirections()
        {
            if (!CanBeginPlacement())
            {
                HideAll();
                return;
            }

            for (int index = 0; index < directionButtons.Length; index++)
                directionButtons[index].gameObject.SetActive(true);
        }

        private void ChooseNorth() => ChooseDirection(GridDirection.North);
        private void ChooseEast() => ChooseDirection(GridDirection.East);
        private void ChooseSouth() => ChooseDirection(GridDirection.South);
        private void ChooseWest() => ChooseDirection(GridDirection.West);

        private void ChooseDirection(GridDirection direction)
        {
            GridCoord? cell = ResolveDeploymentCell();
            if (!cell.HasValue || !_interactionEnabled || _session == null ||
                !_session.TryQueueDeploy(cell.Value, direction))
                return;

            ShowRange(direction);
        }

        internal void ShowRange(GridDirection direction)
        {
            if (!CanBeginPlacement())
            {
                HideRange();
                return;
            }

            GridCoord? cell = ResolveDeploymentCell();
            if (!cell.HasValue)
            {
                HideRange();
                return;
            }

            float worldY = selectionRoot != null
                ? selectionRoot.position.y
                : deploymentTile.position.y;
            GridCoord[] cells = _session.Rules.AttackRange.GetCells(cell.Value, direction);
            for (int index = 0; index < rangePreviews.Length; index++)
            {
                if (index < cells.Length && _session.Rules.Map.Grid.IsValidCell(cells[index]))
                {
                    var center = _session.Rules.Map.Grid.GetWorldCenter(cells[index]);
                    rangePreviews[index].transform.position =
                        new Vector3(center.X, worldY, center.Y);
                    rangePreviews[index].SetActive(true);
                }
                else
                {
                    rangePreviews[index].SetActive(false);
                }
            }
        }

        private GridCoord? ResolveDeploymentCell()
        {
            if (_selectedCell.HasValue)
            {
                return _selectedCell;
            }

            if (deploymentTile != null && _session != null)
            {
                Vector3 tile = deploymentTile.position;
                GridCoord cell = _session.Rules.Map.Grid.GetCell(new Float2(tile.x, tile.z));
                if (_session.Rules.Map.Grid.IsValidCell(cell) &&
                    _session.Rules.Map.IsPathfinderLegal(cell))
                {
                    return cell;
                }
            }

            return null;
        }

        private bool CanBeginPlacement() =>
            _interactionEnabled && _session != null &&
            _session.State.Outcome == BattleOutcome.Running &&
            !_session.State.Pathfinder.IsDeployed &&
            _session.State.Pathfinder.RemainingRedeployTicks == 0 &&
            _session.State.CommandPoints >= _session.State.Pathfinder.NextDeploymentCost;

        private bool IsNewInputConfigured() =>
            battlefieldInputSurface != null &&
            legalCellHints != null && legalCellHints.Length > 0 &&
            Array.TrueForAll(legalCellHints, hint => hint != null) &&
            selectionRoot != null && highlight != null && battleCamera != null &&
            directionButtons != null && directionButtons.Length == 4 &&
            Array.TrueForAll(directionButtons, button => button != null) &&
            rangePreviews != null && rangePreviews.Length == 2 &&
            Array.TrueForAll(rangePreviews, preview => preview != null);

        private bool IsLegacyInputConfigured() =>
            tileButton != null && battleCamera != null && deploymentTile != null &&
            highlight != null && directionButtons != null && directionButtons.Length == 4 &&
            Array.TrueForAll(directionButtons, button => button != null) &&
            rangePreviews != null && rangePreviews.Length == 2 &&
            Array.TrueForAll(rangePreviews, preview => preview != null);

        internal void HideRange()
        {
            if (rangePreviews == null)
                return;
            for (int index = 0; index < rangePreviews.Length; index++)
                rangePreviews[index].SetActive(false);
        }

        private void HideAll()
        {
            if (battlefieldInputSurface != null)
                battlefieldInputSurface.gameObject.SetActive(false);
            if (legalCellHints != null)
                for (int index = 0; index < legalCellHints.Length; index++)
                    if (legalCellHints[index] != null) legalCellHints[index].SetActive(false);
            if (tileButton != null) tileButton.gameObject.SetActive(false);
            if (highlight != null) highlight.SetActive(false);
            if (directionButtons != null)
                for (int index = 0; index < directionButtons.Length; index++)
                    if (directionButtons[index] != null) directionButtons[index].gameObject.SetActive(false);
            if (rangePreviews != null)
                for (int index = 0; index < rangePreviews.Length; index++)
                    if (rangePreviews[index] != null) rangePreviews[index].SetActive(false);
            _selectedCell = null;
            _placementActive = false;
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
