using System;
using System.Collections; 
using System.Collections.Generic;
using System.IO;
using QRCoder;
using SkiaSharp;

namespace QRCodeConsole
{
    public class Program
    {
        static void Main(string[] args)
        {
            string data = "https://unil.ink/"; // Ссылка/текст для кодирования
            string logoPath = "logo.png";          // Имя файла с лого
            string outputPath = "QRCode.png";          // Имя выводного QR

            //Console.WriteLine("Начинаем генерацию...");

            QRCodeGenerator qrGenerator = new QRCodeGenerator();
            QRCodeData qrCodeData = qrGenerator.CreateQrCode(data, QRCodeGenerator.ECCLevel.H); // Коррекция для лого

            bool[,] matrix = ConvertToBoolMatrix(qrCodeData.ModuleMatrix);
            int matrixSize = matrix.GetLength(0);

            //SkiaSharp
            int moduleSize = 100; 
            int margin = 2;      // Белые поля вокруг
            int totalSize = (matrixSize + 2 * margin) * moduleSize;

            using (SKSurface surface = SKSurface.Create(new SKImageInfo(totalSize, totalSize)))
            {
                using (SKCanvas canvas = surface.Canvas)
                {
                    // Фон
                    canvas.Clear(SKColors.White);

                    // Цвет тёмных чатей QR
                    SKColor qrColor = new SKColor(0, 136, 204);

                    using (SKPaint paint = new SKPaint { Color = qrColor, IsAntialias = true, Style = SKPaintStyle.Fill })
                    {
                        float radius = moduleSize / 2.0f; // Скругление

                        canvas.Translate(margin * moduleSize, margin * moduleSize);

                        for (int y = 0; y < matrixSize; y++)
                        {
                            for (int x = 0; x < matrixSize; x++)
                            {
                                if (matrix[y, x]) 
                                {
                                   
                                    SKRect rect = SKRect.Create(x * moduleSize, y * moduleSize, moduleSize, moduleSize);
                                    canvas.DrawRoundRect(rect, radius, radius, paint);

                                    // Сосед справа
                                    if (IsDark(matrix, x + 1, y))
                                    {
                                        SKRect connector = SKRect.Create(
                                            rect.Left + radius, rect.Top,
                                            radius + 1, moduleSize); // плюс пиксель, чтоб убрать щель
                                        canvas.DrawRect(connector, paint);
                                    }
                                    // Сосед снизу
                                    if (IsDark(matrix, x, y + 1))
                                    {
                                        SKRect connector = SKRect.Create(
                                            rect.Left, rect.Top + radius,
                                            moduleSize, radius + 1);
                                        canvas.DrawRect(connector, paint);
                                    }
                                    // Сосед слева
                                    if (IsDark(matrix, x - 1, y))
                                    {
                                        SKRect connector = SKRect.Create(
                                            rect.Left - 1, rect.Top,
                                            radius + 1, moduleSize);
                                        canvas.DrawRect(connector, paint);
                                    }
                                    // Сосед сверху
                                    if (IsDark(matrix, x, y - 1))
                                    {
                                        SKRect connector = SKRect.Create(
                                            rect.Left, rect.Top - 1,
                                            moduleSize, radius + 1);
                                        canvas.DrawRect(connector, paint);
                                    }
                                }
                            }
                        }
                    }

                    // ЛОГО
                    if (File.Exists(logoPath))
                    {
                        using (SKData fileData = SKData.Create(logoPath))
                        using (SKBitmap logoBitmap = SKBitmap.Decode(fileData))
                        {
                            // 22% от кода віделяется под лого
                            float logoSizePixels = totalSize * 0.22f;
                            float logoXY = (totalSize - logoSizePixels) / 2.0f;

                            // Подложка под лого
                            float bgMargin = 15f; // отступ белого фона
                            SKRect bgRect = SKRect.Create(
                                logoXY - bgMargin, logoXY - bgMargin,
                                logoSizePixels + bgMargin * 2, logoSizePixels + bgMargin * 2);

                            using (SKPaint whitePaint = new SKPaint { Color = SKColors.White, IsAntialias = true, Style = SKPaintStyle.Fill })
                            {
                                // Скругление подложки
                                canvas.DrawRoundRect(bgRect, 20, 20, whitePaint);
                            }

                            SKRect destRect = SKRect.Create(logoXY, logoXY, logoSizePixels, logoSizePixels);
                            canvas.DrawBitmap(logoBitmap, destRect);
                        }
                    }
                    //else
                    //{
                    //    Console.WriteLine("Нет лого");
                    //}
                } 

                // Сейв
                using (SKImage image = surface.Snapshot())
                using (SKData encoded = image.Encode(SKEncodedImageFormat.Png, 100))
                using (FileStream stream = File.OpenWrite(outputPath))
                {
                    encoded.SaveTo(stream);
                }

                Console.WriteLine("Готово! Файл сохранен как: " + outputPath);
                Console.ReadKey();
            }
        }

        
        // false если вышли за границы
        static bool IsDark(bool[,] matrix, int x, int y)
        {
            if (x < 0 || y < 0 || x >= matrix.GetLength(1) || y >= matrix.GetLength(0))
                return false;
            return matrix[y, x];
        }

        // Метод для конвертации "списка битовых массивов" (или чего угодно) в простую матрицу bool[,]
        static bool[,] ConvertToBoolMatrix(object rawData)
        {
            // Вариант 1: Если это List<BitArray> (стандарт QRCoder)
            if (rawData is List<BitArray> listParams)
            {
                int size = listParams.Count;
                bool[,] result = new bool[size, size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        result[y, x] = listParams[y][x];
                    }
                }
                return result;
            }

            // Вариант 2: Если это уже bool[,] (в некоторых версиях)
            if (rawData is bool[,] matrix)
            {
                return matrix;
            }

            throw new Exception("Неизвестный формат данных от QRCoder: " + rawData.GetType().Name);
        }
    }
}
    

