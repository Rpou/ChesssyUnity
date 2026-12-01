using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using GameLogic;
using System.Linq;


public class Game : MonoBehaviour
{
    private GameObject chessPiece;
    private GameObject movePlate;
    private SpriteManager spriteManager;
    public GameObject evaluationBar;

    private GameObject[,] positions = new GameObject[8, 8];
    public GameObject[] playerBlack = new GameObject[16];
    public GameObject[] playerWhite = new GameObject[16];
    private Pawn _enPassantTarget;

    private List<string> moves;
    private bool CurrentPlayerIsWhite = true;
    private bool gameOver = false;
    private int halfmoveClock;
    private int fullmoveNumber = 1;

    public bool whiteIsAI = false;
    public bool blackIsAI = true;
    [SerializeField] private bool fastSimulationMode = true;
    [SerializeField, Min(0f)] private float initialAIMoveDelaySeconds = 1f;
    [SerializeField, Min(0f)] private float aiMoveDelaySeconds = 0f;
    [SerializeField, Min(1)] private int maxAIMovesPerFrame = 1;

    public AI blackAI;
    [SerializeField] private AI webBlackAI;
    public AI whiteAI;
    [SerializeField] private Button restartButton;
    private bool aiIsMakingMove = false;
    private bool initialAIMoveDelayApplied = false;
    private GameLogScript gameLogScript;
    private TextMeshProUGUI winnerText;

    void Start()
    {
        moves = new List<string>();
        halfmoveClock = 0;
        fullmoveNumber = 1;
        movePlate = Resources.Load<GameObject>("Objects/MovePlate");
        chessPiece = Resources.Load<GameObject>("Objects/ChessPiece");
        // Load the SpriteManager from Resources
        spriteManager = Resources.Load<SpriteManager>("SpriteManager");
        if (spriteManager == null)
        {
            Debug.LogError("SpriteManager not found! Make sure it's inside the 'Resources' folder.");
        }

        // Initialize white pieces
        playerWhite = new GameObject[]
        {
            CreatePiece<Rook>("white_rook", 0, 0), CreatePiece<Knight>("white_knight", 1, 0),
            CreatePiece<Bishop>("white_bishop", 2, 0), CreatePiece<Queen>("white_queen", 3, 0),
            CreatePiece<King>("white_king", 4, 0), CreatePiece<Bishop>("white_bishop", 5, 0),
            CreatePiece<Knight>("white_knight", 6, 0), CreatePiece<Rook>("white_rook", 7, 0),
            CreatePiece<Pawn>("white_pawn", 0, 1), CreatePiece<Pawn>("white_pawn", 1, 1),
            CreatePiece<Pawn>("white_pawn", 2, 1), CreatePiece<Pawn>("white_pawn", 3, 1),
            CreatePiece<Pawn>("white_pawn", 4, 1), CreatePiece<Pawn>("white_pawn", 5, 1),
            CreatePiece<Pawn>("white_pawn", 6, 1), CreatePiece<Pawn>("white_pawn", 7, 1)
        };

        // Initialize black pieces
        playerBlack = new GameObject[]
        {
            CreatePiece<Rook>("black_rook", 0, 7), CreatePiece<Knight>("black_knight", 1, 7),
            CreatePiece<Bishop>("black_bishop", 2, 7), CreatePiece<Queen>("black_queen", 3, 7),
            CreatePiece<King>("black_king", 4, 7), CreatePiece<Bishop>("black_bishop", 5, 7),
            CreatePiece<Knight>("black_knight", 6, 7), CreatePiece<Rook>("black_rook", 7, 7),
            CreatePiece<Pawn>("black_pawn", 0, 6), CreatePiece<Pawn>("black_pawn", 1, 6),
            CreatePiece<Pawn>("black_pawn", 2, 6), CreatePiece<Pawn>("black_pawn", 3, 6),
            CreatePiece<Pawn>("black_pawn", 4, 6), CreatePiece<Pawn>("black_pawn", 5, 6),
            CreatePiece<Pawn>("black_pawn", 6, 6), CreatePiece<Pawn>("black_pawn", 7, 6)
        };
        CacheSceneReferences();
        TryMakeAIMove();
    }

    private void RestartGame()
    {
        if (gameOver)
        {
            SceneManager.LoadScene("Game");
        }
    }

    public void NextTurn()
    {
        
        evaluationBar.GetComponent<EvaluationBar>().SetEvaluation(this);
        CurrentPlayerIsWhite = !CurrentPlayerIsWhite;
        TryMakeAIMove();
    }

    // Generic method to create a chess piece of a specific type
    private GameObject CreatePiece<T>(string name, int x, int y) where T : Piece
    {
        GameObject obj = Instantiate(chessPiece, new Vector3(0, 0, -1), Quaternion.identity);
        T piece = obj.AddComponent<T>(); // Add the correct piece type

        // Set board position
        piece.SetXBoard(x);
        piece.SetYBoard(y);
        piece.name = name;
        piece.Initialize(this, spriteManager);

        // Set position in the board
        SetPosition(obj);

        return obj;
    }

    public GameObject CheckIfCreateQueenFromPawn(int matrixX, int matrixY, GameObject cp)
    {
        var piece = cp.GetComponent<Piece>();
        if (matrixY == 0 && piece.name == "black_pawn")
        {
            var promotedQueen = CreatePiece<Queen>("black_queen", matrixX, matrixY);
            promotedQueen.GetComponent<Piece>().SetHasMovedState(true);
            ReplacePieceInPlayerArray(playerBlack, cp, promotedQueen);
            cp.SetActive(false);
            return promotedQueen;
        }

        if (matrixY == 7 && piece.name == "white_pawn")
        {
            var promotedQueen = CreatePiece<Queen>("white_queen", matrixX, matrixY);
            promotedQueen.GetComponent<Piece>().SetHasMovedState(true);
            ReplacePieceInPlayerArray(playerWhite, cp, promotedQueen);
            cp.SetActive(false);
            return promotedQueen;
        }

        return cp;
    }

    private static void ReplacePieceInPlayerArray(GameObject[] pieces, GameObject oldPiece, GameObject newPiece)
    {
        for (var i = 0; i < pieces.Length; i++)
        {
            if (pieces[i] != oldPiece) continue;
            pieces[i] = newPiece;
            return;
        }
    }

    private void TryMakeAIMove()
    {
        if (!gameOver && IsCurrentPlayerAI() && !aiIsMakingMove)
        {
            StartCoroutine(MakeAIMoveCoroutine());
        }
    }

    private IEnumerator MakeAIMoveCoroutine()
    {
        aiIsMakingMove = true;
        var moveFailed = false;
        var movesThisFrame = 0;

        if (!initialAIMoveDelayApplied)
        {
            initialAIMoveDelayApplied = true;
            if (initialAIMoveDelaySeconds > 0f)
            {
                yield return new WaitForSeconds(initialAIMoveDelaySeconds);
            }
        }

        while (!gameOver && IsCurrentPlayerAI())
        {
            if (aiMoveDelaySeconds > 0f)
            {
                yield return new WaitForSeconds(aiMoveDelaySeconds);
            }

            if (gameOver || !IsCurrentPlayerAI())
            {
                break;
            }

            AI currentAIController = GetCurrentAIController();
            if (currentAIController == null)
            {
                Debug.LogError($"No AI assigned for {CurrentPlayerIsWhite}.");
                break;
            }

            bool movingPlayer = CurrentPlayerIsWhite;
            currentAIController.MakeMove(this);

            if (!gameOver && CurrentPlayerIsWhite == movingPlayer)
            {
                Debug.LogWarning($"{currentAIController.GetType().Name} did not complete a move for {movingPlayer}.");
                moveFailed = true;
                break;
            }

            if (!ShouldContinueAIMoveLoop())
            {
                break;
            }

            movesThisFrame++;
            if (movesThisFrame >= Mathf.Max(1, maxAIMovesPerFrame))
            {
                movesThisFrame = 0;
                yield return null;
            }
        }

        aiIsMakingMove = false;
        if (!moveFailed)
        {
            TryMakeAIMove();
        }
    }

    private AI GetCurrentAIController()
    {
        if (CurrentPlayerIsWhite)
        {
            return whiteAI;
        }

        if (Application.platform == RuntimePlatform.WebGLPlayer && webBlackAI != null)
        {
            return webBlackAI;
        }

        return blackAI;
    }

    private bool ShouldContinueAIMoveLoop()
    {
        return aiMoveDelaySeconds <= 0f && IsFastSimulationActive();
    }

    private void CacheSceneReferences()
    {
        GameObject sidePanelController = GameObject.Find("SidePanelController");
        if (sidePanelController != null)
        {
            gameLogScript = sidePanelController.GetComponent<GameLogScript>();
        }

        GameObject winnerObject = GameObject.FindGameObjectWithTag("WinnerTag");
        if (winnerObject != null)
        {
            winnerText = winnerObject.GetComponent<TextMeshProUGUI>();
        }

        if (restartButton != null)
        {
            restartButton.onClick.AddListener(RestartGame);
        }
    }

    // worst case: 16 + 16*27(432) + 16 = 464
    public King CheckIfKingInCheck(bool currentPlayerIsWhite, bool isSimulation = false)
    {
        List<GameObject> allPieces = new List<GameObject>();

        allPieces.AddRange(currentPlayerIsWhite ? playerBlack : playerWhite);

        // Check if any opponent piece can attack the king
        foreach (var gameObjectPiece in allPieces)
        {
            if (gameObjectPiece == null || !gameObjectPiece.activeSelf) continue; // Skip if the piece is destroyed

            Piece piece = gameObjectPiece.GetComponent<Piece>();
            King kingInCheck = piece.CanSeeKing();

            if (kingInCheck == null) continue;
            if (!isSimulation)
            {
                kingInCheck.SetInCheck(true);
                Debug.Log($"{currentPlayerIsWhite} King is in Check by {piece.name}");
            }
            return kingInCheck;
        }

        if (isSimulation) return null;

        var playerPieces = currentPlayerIsWhite ? playerWhite: playerBlack;
        foreach (var gameObject in playerPieces)
        {
            if (gameObject == null || !gameObject.activeSelf) continue; // Skip if the piece is destroyed
            Piece piece = gameObject.GetComponent<Piece>();
            if (piece is King king)
            {
                king.SetInCheck(false);
            }
        }
        return null;
    }

    public bool AnyLegalMoves(bool currentPlayerIsWhite)
    {
        List<GameObject> allPieces = new List<GameObject>();

        allPieces.AddRange(currentPlayerIsWhite ? playerWhite : playerBlack);

        // Check if any opponent piece can move
        foreach (var gameObject in allPieces)
        {
            if (gameObject == null || !gameObject.activeSelf) continue;
            Piece piece = gameObject.GetComponent<Piece>();
            (List<Vector2Int> pieceMoves, List<Vector2Int> pieceAttacks) = piece.GetAllLegalMoves();
            if (pieceMoves.Count != 0 || pieceAttacks.Count != 0) return true;
        }

        return false;
    }

    public GameState GetGameState()
    {
        return new GameState(this);
    }

    public GameState CreateNextState(Move move)
    {
        return GetGameState().ApplyMove(move, IsAttackMove(move));
    }

    public void Winner(string playerWinner)
    {
        gameOver = true;
        if (winnerText != null)
        {
            winnerText.enabled = true;
            winnerText.text = playerWinner == null ? "it is a draw!" : playerWinner + " is the winner";
        }

        if (restartButton != null)
        {
            restartButton.gameObject.SetActive(true);
        }
    }

    /// <summary>
    /// Spawns a single moveplate. The moveplate allows the piece to move to that square.
    /// </summary>
    /// <param name="matrixX">The x coordinate</param>
    /// <param name="matrixY">The y coordinate</param>
    /// <param name="piece">The piece in question</param>
    public void SpawnMovePlate(int matrixX, int matrixY, Piece piece)
    {
        float x = matrixX;
        float y = matrixY;

        x *= 0.66f;
        y *= 0.66f;

        x += -2.3f;
        y += -2.3f;

        GameObject mp = Instantiate(movePlate, new Vector3(x, y, -3.0f), Quaternion.identity);

        MovePlate mpScript = mp.GetComponent<MovePlate>();
        mpScript.SetReference(piece.gameObject);
        mpScript.SetCoords(matrixX, matrixY);

    }

    public void SpawnAttackMovePlate(int matrixX, int matrixY, Piece piece)
    {
        float x = matrixX;
        float y = matrixY;

        x *= 0.66f;
        y *= 0.66f;

        x += -2.3f;
        y += -2.3f;

        GameObject mp = Instantiate(movePlate, new Vector3(x, y, -3.0f), Quaternion.identity);

        MovePlate mpScript = mp.GetComponent<MovePlate>();
        mpScript.attack = true;
        mpScript.SetReference(piece.gameObject);
        mpScript.SetCoords(matrixX, matrixY);
    }

    // see king: 646*2(checkKingCheck) +202 + 432(anylegalmoves) + 16. Total: 1942
    public void MakeNextMove(GameObject reference, int matrixX, int matrixY, bool attack)
    {
        if (reference == null)
        {
            Debug.LogError($"MakeNextMove received a null piece reference for target square ({matrixX}, {matrixY}).");
            return;
        }

        Piece piece = reference.GetComponent<Piece>();
        if (piece == null)
        {
            Debug.LogError($"MakeNextMove could not find a Piece component on '{reference.name}'.");
            return;
        }

        var beforeMoveX = piece.GetxBoard();
        var beforeMoveY = piece.GetyBoard();
        var isFastSimulation = IsFastSimulationActive();

        if (attack)
        {
            HandleAttack(piece, matrixX, matrixY);
        }

        SetPositionEmpty(beforeMoveX, beforeMoveY);

        piece.SetXBoard(matrixX);
        piece.SetYBoard(matrixY);
        piece.SetHasMovedState(true);
        piece.SetCoords();

        SetPosition(reference);
        GameObject promotedPiece = CheckIfCreateQueenFromPawn(matrixX, matrixY, reference);
        var wasPromoted = promotedPiece != reference;

        var castled = false;
        if (piece is King movedKing && Math.Abs(beforeMoveX - matrixX) == 2)
        {
            castled = true;
            // if king moved right
            var isRightRook = matrixX > beforeMoveX;
            Rook rook;
            if (isRightRook)
            {
                rook = (Rook)GetPosition(beforeMoveX + 3, beforeMoveY).GetComponent<Piece>();
            }
            else
            {
                rook = (Rook)GetPosition(beforeMoveX - 4, beforeMoveY).GetComponent<Piece>();
            }
            if (rook != null && rook.GetPlayer() == movedKing.GetPlayer())
            {
                MovementPatterns.MoveRookAfterCastlingMove(movedKing, rook, this);
                rook.SetHasMovedState(true);
            }
        }
        if (piece is Pawn pawn && Math.Abs(beforeMoveY - matrixY) == 2)
        {
            SetEnPassantTarget(pawn);
        }
        else
        {
            SetEnPassantTarget(null);
        }
        UpdateMoveCounters(piece, attack);

        bool putInCheck;
        bool opponentHasLegalMoves;

        if (isFastSimulation)
        {
            var updatedState = GetGameState();
            putInCheck = updatedState.IsKingInCheck(!CurrentPlayerIsWhite);
            opponentHasLegalMoves = updatedState.AnyLegalMoves(!CurrentPlayerIsWhite);
        }
        else
        {
            CheckIfKingInCheck(CurrentPlayerIsWhite);
            King king = CheckIfKingInCheck(!CurrentPlayerIsWhite); // 464
            putInCheck = king != null;
            string move = NotationCreater.CreateNotation(piece, beforeMoveX, beforeMoveY,
                matrixX, matrixY, putInCheck, attack, castled, this); // 202
            AddMove(move);
            if (gameLogScript != null)
            {
                gameLogScript.LogMove(this);
            }

            opponentHasLegalMoves = AnyLegalMoves(!CurrentPlayerIsWhite);
        }

        if (!opponentHasLegalMoves)
        {
            if (putInCheck) Winner(CurrentPlayerIsWhite ? "White" : "Black");
            else Winner(null);
        }

        if (wasPromoted)
        {
            Destroy(reference);
        }

        if (!isFastSimulation)
        {
            DestroyMovePlates(); // 16
        }
        NextTurn();
    }

    /// <summary>
    /// Handles taking an opponent piece.
    /// </summary>
    /// <param name="piece"></param>
    /// <param name="matrixX"></param>
    /// <param name="matrixY"></param>
    private void HandleAttack(Piece piece, int matrixX, int matrixY)
    {
        GameObject cp = GetPosition(matrixX, matrixY);
        var isEnPassantCapture = false;
        if (piece is Pawn)
        {
            int plusMinusOne = piece.GetPlayer() ? -1 : 1;
            int enPassantY = matrixY + plusMinusOne;

            if (PositionOnBoard(matrixX, enPassantY))
            {
                var targetPosition = GetPosition(matrixX, enPassantY);
                var possiblePiece = targetPosition != null ? targetPosition.GetComponent<Piece>() : null;
                if (possiblePiece != null && possiblePiece == GetEnPassentTarget())
                {
                    isEnPassantCapture = true;
                    SetPositionEmpty(matrixX, enPassantY);
                    targetPosition.SetActive(false);
                    if (!IsFastSimulationActive())
                    {
                        Debug.Log("Destroying: " + possiblePiece.name);
                    }
                    Destroy(targetPosition);
                }
            }
        }

        if (!isEnPassantCapture && cp != null)
        {
            cp.SetActive(false);
            if (!IsFastSimulationActive())
            {
                Debug.Log("Destroying: " + cp.name);
            }
            Destroy(cp);
        }

    }

    public List<Move> GetPossibleMoves(bool currentPlayerIsWhite)
    {
        List<GameObject> allPieces = new List<GameObject>();
        List<Move> possibleMoves = new List<Move>();

        allPieces.AddRange(currentPlayerIsWhite ? playerWhite: playerBlack);

        // Check if any opponent piece can move
        foreach (var gameObject in allPieces)
        {
            if (gameObject == null || !gameObject.activeSelf) continue;
            Piece piece = gameObject.GetComponent<Piece>();
            (List<Vector2Int> pieceMoves, List<Vector2Int> pieceAttacks) = piece.GetAllLegalMoves();

            foreach (var move in pieceMoves)
            {
                possibleMoves.Add(new Move(piece, move));
            }

            foreach (var move in pieceAttacks)
            {
                possibleMoves.Add(new Move(piece, move, true));
            }
        }

        return possibleMoves;
    }

    public List<Move> GetPossibleMoves()
    {
        return GetPossibleMoves(CurrentPlayerIsWhite);
    }

    public bool IsAttackMove(Move move)
    {
        if (GetPosition(move.GetMatrixX(), move.GetMatrixY()) != null)
        {
            return true;
        }

        Piece piece = move.GetPiece();
        if (piece == null)
        {
            var gameObject = GetPosition(move.GetFromMatrixX(), move.GetFromMatrixY());
            piece = gameObject != null ? gameObject.GetComponent<Piece>() : null;
        }

        if (piece is not Pawn pawn)
        {
            return false;
        }

        if (move.GetMatrixX() == move.GetFromMatrixX())
        {
            return false;
        }

        var enPassantTarget = GetEnPassentTarget();
        return enPassantTarget != null &&
               enPassantTarget.GetxBoard() == move.GetMatrixX() &&
               enPassantTarget.GetyBoard() == pawn.GetyBoard();
    }

    public bool PositionOnBoard(int x, int y)
    {
        return x >= 0 && y >= 0 && x < positions.GetLength(0) && y < positions.GetLength(1);
    }

    // worst case: 16
    public void DestroyMovePlates()
    {
        GameObject[] movePlates = GameObject.FindGameObjectsWithTag("MovePlate");
        for (int i = 0; i < movePlates.Length; i++)
        {
            movePlates[i].SetActive(false);
            Destroy(movePlates[i]);
        }
    }

    public void SetPosition(GameObject obj)
    {
        Piece piece = obj.GetComponent<Piece>();

        positions[piece.GetxBoard(), piece.GetyBoard()] = obj;
    }

    public void SetPositionEmpty(int x, int y)
    {
        positions[x, y] = null;
    }

    public GameObject GetPosition(int x, int y)
    {
        return positions[x, y];
    }


    public bool GetCurrentPlayer()
    {
        return CurrentPlayerIsWhite;
    }

    public bool IsGameOver()
    {
        return gameOver;
    }

    public bool IsFastSimulationActive()
    {
        return fastSimulationMode && whiteIsAI && blackIsAI;
    }

    public void AddMove(string move)
    {
        moves.Add(move);
    }

    public List<string> GetMoves()
    {
        return moves;
    }

    public int GetHalfmoveClock()
    {
        return halfmoveClock;
    }

    public int GetFullmoveNumber()
    {
        return fullmoveNumber;
    }

    public void SetEnPassantTarget(Pawn pawn)
    {
        _enPassantTarget = pawn;
    }

    public Pawn GetEnPassentTarget()
    {
        return _enPassantTarget;
    }

    public bool IsCurrentPlayerAI()
    {
        return (CurrentPlayerIsWhite && whiteIsAI) ||
           (!CurrentPlayerIsWhite && blackIsAI);
    }

    private void UpdateMoveCounters(Piece movedPiece, bool wasCapture)
    {
        if (movedPiece is Pawn || wasCapture)
        {
            halfmoveClock = 0;
        }
        else
        {
            halfmoveClock++;
        }

        if (!CurrentPlayerIsWhite)
        {
            fullmoveNumber++;
        }
    }
}
