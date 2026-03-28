using ChessChallenge.API;
using ChessChallenge.Chess;
using System;
using System.Collections;
using System.Diagnostics.Metrics;
using System.Linq;
public class MyBot : IChessBot
{
    int[] pieceValues = { 0, 1, 3, 3, 5, 9, 100 };

    public enum EntryType { Exact, LowerBound, UpperBound }

    public struct TTEntry
    {
        public ulong zobristKey;
        public int depth;
        public int value;
        public EntryType entryType;
        public ChessChallenge.API.Move bestMove;
    }

    TTEntry[] transpositionTable = new TTEntry[1 << 20]; // taille 1 million

    int[] pawn_value =
    {
        0,0,0,0,0,0,0,0,
        2,2,2,1,1,2,2,2,
        1,1,1,2,2,1,1,1,
        2,2,2,3,3,2,2,2,
        2,2,2,3,3,2,2,2,
        1,1,1,4,4,1,1,1,
        2,2,2,5,5,2,2,2,
        0,0,0,0,0,0,0,0,

    };
    int[] knight_value =
    {
        0,0,0,0,0,0,0,0,
        0,1,1,1,1,1,1,0,
        0,1,2,2,2,2,1,0,
        0,1,2,0,0,2,1,0,
        0,1,2,0,0,2,1,0,
        0,1,2,2,2,2,1,0,
        0,1,1,1,1,1,1,0,
        0,0,0,0,0,0,0,0,

    };
    int[] bishop_value =
    {
        4,3,2,0,0,2,3,4,
        3,4,3,2,2,3,4,3,
        2,3,4,3,3,4,3,2,
        0,2,3,4,4,3,2,0,
        0,2,3,4,4,3,2,0,
        2,3,4,3,3,4,3,2,
        3,4,3,2,2,3,4,3,
        4,3,2,0,0,2,3,4,

    };

    int[] rook_value =
    {
        0,1,2,3,3,2,1,0,
        1,2,3,4,4,3,2,1,
        0,0,1,2,2,1,0,0,
        0,0,2,3,3,2,0,0,
        0,0,0,2,2,0,0,0,
        1,1,1,2,2,0,0,0,
        3,3,3,4,4,3,3,3,
        4,4,4,5,5,4,4,4
    };

    int[] king_value =
    {
        3,3,2,1,1,2,3,3,
        2,2,1,0,0,1,2,2,
        0,0,0,-1,-1,0,0,0,
        -1,-1,-1,-2,-2,-1,-1,-1,
        -1,-1,-1,-2,-2,-1,-1,-1,
        -3,-3,-3,-3,-3,-3,-3,-3,
        -4,-4,-4,-4,-4,-4,-4,-4,
        -6,-6,-6,-7,-7,-7,-7,-7
    };

    int[] king_endgame_value =
    {
        -2,-1,0,0,0,0,-1,-2,
        -1,0,1,1,1,1,0,-1,
        0,1,2,2,2,2,0,1,0,
        0,2,3,4,4,3,2,0,
        0,2,3,4,4,3,2,0,
        0,1,2,2,2,2,0,1,0,
        -1,0,1,1,1,1,0,-1,
        -2,-1,0,0,0,0,-1,-2

    };

    int[] pawn_endgame_value =
    {
        0,0,0,0,0,0,0,0,
        1,1,1,1,1,1,1,1,
        2,2,2,2,2,2,2,2,
        3,3,3,3,3,3,3,3,
        4,4,4,4,4,4,4,4,
        5,5,5,5,5,5,5,5,
        6,6,6,6,6,6,6,6,
        0,0,0,0,0,0,0,0,

    };
    public int piece_value_on_square(Square sq,Piece piece,ChessChallenge.API.Board board,bool is_endgame)
    {
        int value = 0;
        int index = piece.Square.Index;
        if (!piece.IsWhite)
        {
            index = index ^ 56;
        }
        if (piece.IsPawn)
        {
            switch (is_endgame)
            {
                case (false):
                    value = pawn_value[index];
                    break;
                case (true):
                    value = pawn_endgame_value[index];
                    break;
            }  

        }
        if (piece.IsKnight)
        {
            value = knight_value[index];
        }
        if (piece.IsBishop)
        {
            value = bishop_value[index];
        }
        if (piece.IsRook)
        {
            value = rook_value[index]-1;
        }
        if (piece.IsKing)
        {
            switch (is_endgame)
            {
                case (false):
                    value = king_value[index];
                    break;
                case (true):
                    value = king_endgame_value[index];
                    break;
            }
        }
        return value;
    }

    public int Evaluate_Board(ChessChallenge.API.Board board)
    {
        int score = 0;
        ChessChallenge.API.PieceList[] piecelist = board.GetAllPieceLists();

        int minorPieces =
        board.GetPieceList(PieceType.Bishop, true).Count +
        board.GetPieceList(PieceType.Bishop, false).Count +
        board.GetPieceList(PieceType.Knight, true).Count +
        board.GetPieceList(PieceType.Knight, false).Count;

        int rooks =
            board.GetPieceList(PieceType.Rook, true).Count +
            board.GetPieceList(PieceType.Rook, false).Count;

        int queens =
            board.GetPieceList(PieceType.Queen, true).Count +
            board.GetPieceList(PieceType.Queen, false).Count;

        bool is_endgame = (queens == 0 && rooks <= 2)
 || (queens == 1 && rooks == 0 && minorPieces <= 2);

        foreach (ChessChallenge.API.PieceList pieces in piecelist)
        {
            for (int i = 0; i < pieces.Count; i++)
            {
                Piece piece = pieces.GetPiece(i);
                int piece_value = 0;
                piece_value += pieceValues[(int)piece.PieceType] * 5;
                piece_value += piece_value_on_square(piece.Square, piece, board,is_endgame);


                if (piece.IsWhite)
                {
                    score += piece_value;
                }
                else
                {
                    score += piece_value * -1;
                }
                
            }
        }

        Square white_king = board.GetKingSquare(true);
        Square black_king = board.GetKingSquare(false);

        if (white_king == new Square(BoardHelper.g1 )|| white_king == new Square(BoardHelper.c1))
        {
            score += 5;
        }
        if(black_king == new Square(BoardHelper.g8) || black_king == new Square(BoardHelper.c8))
        {
            score -= 5;
        }
        if (board.IsDraw())
        {
            score = 0;
        }
        return score;
    }

    public int MinMax(ChessChallenge.API.Board board, int depth, int alpha, int beta)
    {

        ulong key = board.ZobristKey;
        int ttIndex = GetTTIndex(key);
        TTEntry entry = transpositionTable[ttIndex];

        if (entry.zobristKey == key && entry.depth >= depth)
        {
            if (entry.entryType == EntryType.Exact)
                return entry.value;
            else if (entry.entryType == EntryType.LowerBound)
                alpha = Math.Max(alpha, entry.value);
            else if (entry.entryType == EntryType.UpperBound)
                beta = Math.Min(beta, entry.value);

            if (alpha >= beta)
                return entry.value;
        }

        // Checkmate or stalemate
        if (board.GetLegalMoves().Length == 0)
        {
            if (board.IsInCheck())
            {
                // Side to move is checkmated
                return board.IsWhiteToMove
                    ? -10000 - depth
                    : 10000 + depth;
            }
            else
            {
                // Stalemate
                return 0;
            }
        }

        // Draw by repetition, 50-move rule, insufficient material
        if (board.IsDraw())
        {
            return 0;
        }

        // Depth cutoff
        if (depth == 0)
        {
            return Evaluate_Board(board);
        }

        int best_score = int.MinValue;
        EntryType entryType = EntryType.UpperBound;
        //max for white
        if (board.IsWhiteToMove)
        {
            ChessChallenge.API.Move[] moves = board.GetLegalMoves();
            moves = orderMoves(board, moves);
            int score = 0;
            best_score = int.MinValue;
            foreach (ChessChallenge.API.Move move in moves)
            {
                board.MakeMove(move);
                score = MinMax(board, depth - 1, alpha, beta);
                board.UndoMove(move);
                if (score > best_score)
                {
                    best_score = score;
                    entryType = EntryType.Exact;
                }
                alpha = Math.Max(alpha, best_score);
                if (alpha >= beta)
                {
                    entryType = EntryType.LowerBound;
                    break;
                }
            }

        }
        else
        {
            best_score = int.MaxValue;
            ChessChallenge.API.Move[] moves = board.GetLegalMoves();
            moves = orderMoves(board, moves);
            int score = 0;
            foreach (ChessChallenge.API.Move move in moves)
            {
                board.MakeMove(move);
                score = MinMax(board, depth - 1, alpha, beta);
                board.UndoMove(move);
                if (score < best_score)
                {
                    best_score = score;
                    entryType = EntryType.Exact;
                }
                beta = Math.Min(beta, best_score);
                if (alpha >= beta)
                {
                    entryType = EntryType.UpperBound;
                    break;
                }
            }
        }

        transpositionTable[ttIndex] = new TTEntry()
        {
            zobristKey = key,
            depth = depth,
            value = best_score,
            entryType = entryType
        };
        return best_score;
    }

    int GetTTIndex(ulong zobristKey)
    {
        return (int)(zobristKey % (ulong)transpositionTable.Length);
    }

    public int score_move(ChessChallenge.API.Move move, ChessChallenge.API.Board board)
    {
        int value = 0;
        if (move.IsCapture)
        {
            Piece captured = board.GetPiece(move.TargetSquare);
            Piece attacker = board.GetPiece(move.StartSquare);

            value += 100 * pieceValues[(int)captured.PieceType]
       - pieceValues[(int)attacker.PieceType];

        }

        if (move.IsCastles)
        {
            value += 3;
        }
        if (move.IsPromotion)
        {
            value += 7;
        }
        if (board.IsInCheckmate())
        {
            value = int.MaxValue;
        }
        return value;
    }
    public ChessChallenge.API.Move[] orderMoves(ChessChallenge.API.Board board, ChessChallenge.API.Move[] movelist)
    {

        return movelist
        .OrderByDescending(m => score_move(m,board))
        .ToArray();

    }

    public ChessChallenge.API.Move Think(ChessChallenge.API.Board board, Timer timer)
    {
        Array.Clear(transpositionTable, 0, transpositionTable.Length);

        ChessChallenge.API.Move[] moves = board.GetLegalMoves();
        ChessChallenge.API.Move best_move = moves[0];
        moves = orderMoves(board,moves);
        int legalMoves = board.GetLegalMoves().Length;
        int maxDepth = 5;
        if (legalMoves <= 5) maxDepth += 2;
        else if (legalMoves <= 10) maxDepth += 1;
        Console.WriteLine(timer.MillisecondsRemaining);
        if(timer.MillisecondsRemaining > 50000)//50sec
        {
            maxDepth += 1;
        }else if (timer.MillisecondsRemaining < 30000)// 30sec
        {
            maxDepth -= 1;
        }

            int best_score = 0;
        if (board.IsWhiteToMove)
        {
            best_score = int.MinValue;
        }
        else
        {
            best_score = int.MaxValue;
        }
        foreach (ChessChallenge.API.Move move in moves)
        {
            board.MakeMove(move);
            int score = MinMax(board, maxDepth - 1,int.MinValue,int.MaxValue);
            board.UndoMove(move);
            if (board.IsWhiteToMove)
            {
                if (score > best_score)
                {
                    best_score = score;
                    best_move = move;
                }
            }
            else
            {
                if (score < best_score)
                {
                    best_score = score;
                    best_move = move;
                }
            }


        }
        Console.WriteLine($"{best_score} , {maxDepth}");
        return best_move;
    }
}