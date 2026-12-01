using System;
using System.Collections;
using System.Collections.Generic;
using System.Resources;
using GameLogic;
using UnityEngine;
using UnityEngine.EventSystems;

public class MovePlate : MonoBehaviour, IPointerClickHandler
{

    public GameObject controller;

    GameObject reference = null;

    //Board Position
    int matrixX;
    int matrixY;

    // False: movement, true: attacking
    public bool attack = false;

    public void Start(){
        if(attack){
            //change to red
            gameObject.GetComponent<SpriteRenderer>().color = new Color(1.0f, 0.0f, 0.0f, 1.0f);
        }
    }

    // worst case: 202 + 48 + 16 = 266
    public void OnPointerClick(PointerEventData eventData)
    {
        if (!isActiveAndEnabled || eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        controller = GameObject.FindGameObjectWithTag("GameController");
        Game game = controller.GetComponent<Game>();
        if (!game.IsGameOver() && !game.IsCurrentPlayerAI())
        {
            game.MakeNextMove(reference, matrixX, matrixY, attack);
        }
    }


    public void SetCoords(int x, int y){
        matrixX = x;
        matrixY = y;
    }

    public void SetReference(GameObject obj){
        reference = obj;
    }

    public GameObject GetReference(){
        return reference;
    }

}
