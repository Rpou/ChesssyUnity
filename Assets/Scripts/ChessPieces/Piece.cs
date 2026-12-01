using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public abstract class Piece : MonoBehaviour, IPointerClickHandler
{
    protected Game game;
    protected SpriteManager spriteManager;
    
    private int _xBoard = -1;
    private int _yBoard = -1;
    private bool _player;
    private bool _hasMoved;

    private List<Vector2Int> _moveSquares;
    private List<Vector2Int> _attackSquares;

    private void InitializeInternal(Game gameInstance, SpriteManager loadedSpriteManager)
    {
        game = gameInstance;
        spriteManager = loadedSpriteManager;
        if (spriteManager == null)
        {
            spriteManager = Resources.Load<SpriteManager>("SpriteManager");
        }

        if (spriteManager != null)
        {
            // Set the piece sprite based on name
            GetComponent<SpriteRenderer>().sprite = spriteManager.GetSprite(name);
        }

        // Determine player color based on name
        _player = name.StartsWith("black") ? false : true;

        // Set position on board
        SetCoords();
    }

    public void Initialize(Game gameInstance, SpriteManager loadedSpriteManager)
    {
        InitializeInternal(gameInstance, loadedSpriteManager);
    }

    private void Start()
    {
        if (game != null && spriteManager != null)
        {
            return;
        }

        var gameController = GameObject.FindGameObjectWithTag("GameController");
        var gameFromScene = gameController != null ? gameController.GetComponent<Game>() : null;
        InitializeInternal(gameFromScene, null);
    }
    
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left &&
            !game.IsGameOver() && !game.IsCurrentPlayerAI() && game.GetCurrentPlayer() == _player)
        {
            game.DestroyMovePlates();  // Remove any existing move plates
            AllLegalMovesSpawnMovePlate(); // Generate new move plates
        }
    }

    public void AllLegalMovesSpawnMovePlate()
    {
        (_moveSquares, _attackSquares) = MovementPatterns.GetPieceMoves(this, game);
        MovementPatterns.SpawnAllMovePlates(_moveSquares, _attackSquares, this, game);
    }
    
    public abstract King CanSeeKing();

    public void SetCoords()
    {
        float x = _xBoard;
        float y = _yBoard;

        // Scale position to fit the board
        x *= 0.66f;
        y *= 0.66f;

        // Offset to align with the board correctly
        x += -2.3f;
        y += -2.3f;

        // Move the piece to the calculated position
        this.transform.position = new Vector3(x, y, -1.0f);
    }

    public bool GetPlayer()
    {
        return _player;
    }

    public bool GetHasMovedState()
    {
        return _hasMoved;
    }

    public void SetHasMovedState(bool hasMoved)
    {
        _hasMoved = hasMoved;
    }

    public int GetxBoard()
    {
        return _xBoard;
    }

    public int GetyBoard()
    {
        return _yBoard;
    }

    public (List<Vector2Int> movableSquares, List<Vector2Int> attackableSquares) GetAllLegalMoves()
    {
        (_moveSquares, _attackSquares) = MovementPatterns.GetPieceMoves(this, game);
        var legalMoveableSquares = new List<Vector2Int>();
        var legalAttackableSquares = new List<Vector2Int>();
        foreach (var move in _moveSquares)
        {
            if (MovementPatterns.IsMoveSafe(move.x, move.y, this, game)) legalMoveableSquares.Add(move);
        }
        foreach (var attack in _attackSquares)
        {
            if (MovementPatterns.IsMoveSafe(attack.x, attack.y, this, game)) legalAttackableSquares.Add(attack);
        }

        return (legalMoveableSquares, legalAttackableSquares);
    }

    public abstract List<Vector2Int> GetMoveSquares();
    public abstract List<Vector2Int> GetAttackSquares();
    
    public void SetXBoard(int x) { _xBoard = x; }
    public void SetYBoard(int y) { _yBoard = y; }
    public abstract int GetWorth();
}
