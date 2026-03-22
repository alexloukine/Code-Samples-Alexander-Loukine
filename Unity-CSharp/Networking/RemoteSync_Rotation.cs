using Photon.Pun;
using System.Collections.Generic;
using UnityEngine;

public class RemoteSync_Rotation : MonoBehaviourPun, IPunObservable
{
    private Quaternion startRot = Quaternion.identity;
    private Quaternion networkRotation = Quaternion.identity;
    private float tRotation = 0;

    public void Update()
    {
        if (photonView.IsMine) return;
        UpdateRotation();
    }

    void UpdateRotation()
    {
        tRotation += 0.6f * PhotonNetwork.SerializationRate * Time.deltaTime;
        transform.localRotation = Quaternion.Lerp(startRot, networkRotation, tRotation);
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            stream.SendNext(transform.localRotation);
        }
        else
        {
            tRotation = 0f;
            startRot = transform.localRotation;
            networkRotation = (Quaternion)stream.ReceiveNext();
        }
    }
}