namespace ChessChallenge.Example
{
    using ChessChallenge.API;
    using ChessChallenge.Chess;
    using System;
    using System.Linq;
    public class EvilBot : IChessBot
    {
        int[] pieceValues = { 0, 1, 3, 3, 5, 9, 100 };
        int[] pawn_value =
        {
        0,0,0,0,0,0,0,0,
        2,2,2,1,1,2,2,2,
        1,1,1,2,2,1,1,1,
        2,2,2,3,3,2,2,2,
        2,2,2,3,3,2,2,2,
        1,1,1,2,2,1,1,1,
        2,2,2,1,1,2,2,2,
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

        public int piece_value_on_square(Square sq, Piece piece, ChessChallenge.API.Board board)
        {
            int value = 0;
            int index = piece.Square.Index;
            if (piece.IsPawn)
            {
                value = pawn_value[index];
            }
            if (piece.IsKnight)
            {
                value = knight_value[index];
            }
            if (piece.IsBishop)
            {
                value = bishop_value[index];
            }
            return value;
        }

        public int Evaluate_Board(ChessChallenge.API.Board board)
        {
            int score = 0;
            ChessChallenge.API.PieceList[] piecelist = board.GetAllPieceLists();
            foreach (ChessChallenge.API.PieceList pieces in piecelist)
            {
                for (int i = 0; i < pieces.Count; i++)
                {
                    Piece piece = pieces.GetPiece(i);
                    int piece_value = 0;
                    piece_value += pieceValues[(int)piece.PieceType];
                    piece_value += piece_value_on_square(piece.Square, piece, board);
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

            if (white_king == new Square(BoardHelper.g1) || white_king == new Square(BoardHelper.c1))
            {
                score += 5;
            }
            if (black_king == new Square(BoardHelper.g8) || black_king == new Square(BoardHelper.c8))
            {
                score -= 5;
            }

            if (board.IsInCheckmate())
            {
                if (board.IsWhiteToMove)
                {
                    score = int.MinValue;
                }
                else
                {
                    score = int.MaxValue;
                }
            }
            if (board.IsDraw())
            {
                score = 0;
            }
            return score;
        }

        public int MinMax(ChessChallenge.API.Board board, int depth, int alpha, int beta)
        {
            if (depth == 0 || board.GetLegalMoves().Length == 0 || board.IsDraw())
            {
                return Evaluate_Board(board);
            }
            int best_score = int.MinValue;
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
                    best_score = Math.Max(best_score, score);
                    alpha = Math.Max(best_score, alpha);
                    if (alpha >= beta)
                    {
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
                    best_score = Math.Min(best_score, score);
                    beta = Math.Min(best_score, beta);
                    if (alpha >= beta)
                    {
                        break;
                    }
                }
            }
            return best_score;
        }

        public int score_move(ChessChallenge.API.Move move, ChessChallenge.API.Board board)
        {
            int value = 0;
            if (move.IsCapture)
            {
                value += 5;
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
            .OrderByDescending(m => score_move(m, board))
            .ToArray();

        }

        public ChessChallenge.API.Move Think(ChessChallenge.API.Board board, Timer timer)
        {
            ChessChallenge.API.Move[] moves = board.GetLegalMoves();
            ChessChallenge.API.Move best_move = moves[0];
            moves = orderMoves(board, moves);
            int maxDepth = 5;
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
                int score = MinMax(board, maxDepth - 1, int.MinValue, int.MaxValue);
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
            return best_move;
        }
    }
}