using UnityEngine;
namespace ScrollerAssignment
{
    [RequireComponent(typeof(Camera))]
    public sealed class FrostworksCamera : MonoBehaviour
    {
        public Transform target;
        public Rect worldBounds=new Rect(-22,-7,44,17);
        public float smoothing=.18f;
        Vector3 velocity;
        Camera view;
        void Awake(){view=GetComponent<Camera>();}
        void Start(){if(target)transform.position=Desired();}
        Vector3 Desired()
        {
            float halfH=view.orthographicSize,halfW=halfH*view.aspect;
            float x=worldBounds.width<2*halfW?worldBounds.center.x:Mathf.Clamp(target.position.x,worldBounds.xMin+halfW,worldBounds.xMax-halfW);
            float y=worldBounds.height<2*halfH?worldBounds.center.y:Mathf.Clamp(target.position.y+1f,worldBounds.yMin+halfH,worldBounds.yMax-halfH);
            return new Vector3(x,y,-10);
        }
        void LateUpdate(){if(target && Time.timeScale>0)transform.position=Vector3.SmoothDamp(transform.position,Desired(),ref velocity,smoothing);}
    }
}
