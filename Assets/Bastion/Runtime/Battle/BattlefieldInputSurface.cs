using UnityEngine;
using UnityEngine.EventSystems;

namespace Bastion.Runtime.Battle
{
    public sealed class BattlefieldInputSurface : MonoBehaviour, IPointerClickHandler
    {
        private DeploymentInputController _controller;

        internal void Bind(DeploymentInputController controller) =>
            _controller = controller;

        internal void Unbind() => _controller = null;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_controller != null &&
                eventData.button == PointerEventData.InputButton.Left)
            {
                _controller.TrySelectScreenPosition(eventData.position);
            }
        }
    }
}
