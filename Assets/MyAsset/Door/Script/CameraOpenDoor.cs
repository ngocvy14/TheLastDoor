using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CameraDoorScript
{
    public class CameraOpenDoor : MonoBehaviour
    {
        public float DistanceOpen = 3;
        public GameObject text;
        public PlayerInventory playerInventory;

        void Start()
        {
            if (playerInventory == null)
            {
                playerInventory = GetComponentInParent<PlayerInventory>() 
                                  ?? GetComponent<PlayerInventory>() 
                                  ?? FindFirstObjectByType<PlayerInventory>();
            }
        }

        void Update()
        {
            RaycastHit hit;
            if (Physics.Raycast(transform.position, transform.forward, out hit, DistanceOpen))
            {
                DoorScript.Door door = hit.transform.GetComponent<DoorScript.Door>() 
                                       ?? hit.transform.GetComponentInParent<DoorScript.Door>();
                if (door != null)
                {
                    if (text != null) text.SetActive(true);

                    if (Input.GetKeyDown(KeyCode.E))
                    {
                        bool isKnob = door.IsKnob(hit.transform);
                        door.Interact(playerInventory, isKnob, out string msg);
                    }
                }
                else
                {
                    if (text != null) text.SetActive(false);
                }
            }
            else
            {
                if (text != null) text.SetActive(false);
            }
        }
    }
}
