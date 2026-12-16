using System;
using System.Collections.Generic;
using System.Text;

namespace Ecommerce_Book_Project.Utility
{
    public class NumberToWords
    {
        
            static string[] ones =
            {
            "", "One", "Two", "Three", "Four", "Five",
            "Six", "Seven", "Eight", "Nine", "Ten",
            "Eleven", "Twelve", "Thirteen", "Fourteen",
            "Fifteen", "Sixteen", "Seventeen", "Eighteen",
            "Nineteen"
        };

            static string[] tens =
            {
            "", "", "Twenty", "Thirty", "Forty",
            "Fifty", "Sixty", "Seventy", "Eighty", "Ninety"
        };

            public static string Convert(long n)
            {
                if (n == 0)
                    return "Zero Rupees Only";

                string result = "";

                if (n >= 10000000)
                {
                    result += Convert(n / 10000000).Replace(" Rupees Only", "") + " Crore ";
                    n %= 10000000;
                }

                if (n >= 100000)
                {
                    result += Convert(n / 100000).Replace(" Rupees Only", "") + " Lakh ";
                    n %= 100000;
                }

                if (n >= 1000)
                {
                    result += Convert(n / 1000).Replace(" Rupees Only", "") + " Thousand ";
                    n %= 1000;
                }

                if (n >= 100)
                {
                    result += ones[n / 100] + " Hundred ";
                    n %= 100;
                }

                if (n >= 20)
                {
                    result += tens[n / 10] + " ";
                    n %= 10;
                }

                if (n > 0)
                    result += ones[n];

                return result.Trim() + " Rupees Only";
            }
        }
    }

