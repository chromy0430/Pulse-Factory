using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using PulseFactory.Menu;
using PulseFactory.Progression;

namespace PulseFactory.UI
{
    // Draw the preview from the same receipt that the construction controller will remove.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DemolitionOverlay : MaskableGraphic
    {
        private BuildController build;
        private Camera view;
        private RectTransform pointer;
        private bool showing;
        private readonly Color tint = new Color(.54f,.09f,.04f,.095f);
        private readonly Color edge = new Color(1f,.42f,.23f,.95f);
        public static void Attach(RectTransform hud, BuildController controller)
        {
            var rect = PFUI.Rect("DemolitionOverlay", hud, Vector2.zero, Vector2.one);
            PFUI.Stretch(rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            rect.SetAsFirstSibling();
            var overlay = rect.gameObject.AddComponent<DemolitionOverlay>();
            overlay.build = controller;
            overlay.raycastTarget = false;
            var cursor = PFUI.Icon("Demolish cursor", rect, "Trash", Vector2.zero, 26);
            cursor.color = new Color(1f,.55f,.36f);
            overlay.pointer = cursor.rectTransform;
            cursor.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            bool active = build && build.BuildMode == "Demolition" && !PFMenuScreen.BlocksGameplay && !ProgressionUI.IsOpen;
            if (!active && !showing) return;
            showing = active;
            if (!view) view = Camera.main;
            var mouse = Mouse.current;
            bool cursor = active && mouse != null && !BuildPointer.IsOverUI();
            pointer.gameObject.SetActive(cursor);
            var target = cursor ? build.DemolitionTarget : null;
            DemolitionOutlineTarget.Set(view, target && target.Available ? target.GetComponent<BuildingRuntime>() : null);
            if (cursor)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,mouse.position.ReadValue(),null,out var pos);
                pointer.localPosition = pos + new Vector2(13,-11);
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!showing || !view) return;
            var r = rectTransform.rect;
            Quad(mesh,r.min,new Vector2(r.xMin,r.yMax),r.max,new Vector2(r.xMax,r.yMin),tint);
            var target = build.DemolitionTarget;
            if (!target || !target.Available) return;
            if (target.Cable) { Wire(mesh,target.Cable); return; }
            if (!target.TryGetComponent<BuildingRuntime>(out var factory)) return;
            foreach (var slot in factory.Ports)
                if (slot.ConnectedCable) Wire(mesh,slot.ConnectedCable);
        }

        protected override void OnDisable()
        {
            DemolitionOutlineTarget.Set(null, null);
            showing = false;
            if (pointer) pointer.gameObject.SetActive(false);
            base.OnDisable();
        }

        private void Wire(VertexHelper mesh,PowerCable cable)
        {
            if(cable.SourcePort?.Anchor && cable.TargetPort?.Anchor)
                Segment(mesh,cable.SourcePort.Anchor.position,cable.TargetPort.Anchor.position);
        }

        private void Segment(VertexHelper mesh,Vector3 a,Vector3 b)
        {
            Vector3 sa=view.WorldToScreenPoint(a), sb=view.WorldToScreenPoint(b);
            if (sa.z<view.nearClipPlane || sb.z<view.nearClipPlane) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,sa,null,out var pa);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,sb,null,out var pb);
            Vector2 n=Vector2.Perpendicular((pb-pa).normalized)*2.4f;
            Quad(mesh,pa-n,pa+n,pb+n,pb-n,edge);
        }

        private static void Quad(VertexHelper mesh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
        {
            int i=mesh.currentVertCount;
            mesh.AddVert(a,color,Vector2.zero);mesh.AddVert(b,color,Vector2.zero);
            mesh.AddVert(c,color,Vector2.zero);mesh.AddVert(d,color,Vector2.zero);
            mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i,i+2,i+3);
        }
    }
}
