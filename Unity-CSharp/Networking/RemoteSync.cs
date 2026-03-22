using Photon.Pun;
using UnityEngine;

public class RemoteSync : MonoBehaviourPun, IPunObservable
{
    private Vector3 m_NetworkPosition;

    private Vector3 startPos;
    private float t = 0;

    public void Awake()
    {
        m_NetworkPosition = Vector3.zero;
    }


    public void Update()
    {
        if (!this.photonView.IsMine)
        {
            t += 0.6f * PhotonNetwork.SerializationRate * Time.deltaTime;
            transform.localPosition = Vector3.Lerp(startPos, this.m_NetworkPosition, t);
        }
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
                stream.SendNext(transform.localPosition);
        }
        else
        {
        //position
            t = 0f;
            startPos = transform.localPosition;
            this.m_NetworkPosition = (Vector3)stream.ReceiveNext();
        }
    }
}