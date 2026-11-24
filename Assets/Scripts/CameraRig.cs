using UnityEngine;

public class CameraRig : MonoBehaviour
{
    public Camera cam;
    public Transform camTransform;
    public Transform myTransform;
    [SerializeField] int focusOffset = -4;
    [SerializeField] int yawSpeed = 100;
    public GenSide rotatingTo = GenSide.Center;
    [SerializeField] float edgeUp;
    [SerializeField] float edgeBottom;

    
    void LateUpdate()
    {
        if (Ga.me.team.playersBrain == null) return;
        Vector3 followPos = focusOffset * myTransform.forward + Ga.me.team.playersBrain.myTransform.position;
        cameraFollowAsymptotic();
        int dir = (int)rotatingTo - 1;
        myTransform.Rotate(dir * yawSpeed * Time.deltaTime * Vector3.up);
        
        void cameraFollowAsymptotic()
        {

            float followSpeed = 0.05f;
            float x = myTransform.position.x;
            float z = myTransform.position.z;
        
            x += (followPos.x - x) * followSpeed;
            z += (followPos.z - z) * followSpeed;
            z = Mathf.Clamp(z, edgeBottom, edgeUp);
            myTransform.position = new Vector3(x, myTransform.position.y, z);
        }

    }
    


}
