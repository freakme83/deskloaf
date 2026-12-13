using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Web.Script.Serialization;

namespace DeskLoafWin
{
    internal static class JsonUtil
    {
        public static Dictionary<string, object> ParseObject(string json, string context)
        {
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = int.MaxValue;
            object parsed;
            try
            {
                parsed = serializer.DeserializeObject(json);
            }
            catch (Exception ex)
            {
                throw new InvalidDataException(string.Format("Invalid JSON in {0}: {1}", context, ex.Message), ex);
            }

            Dictionary<string, object> dict = parsed as Dictionary<string, object>;
            if (dict == null)
            {
                throw new InvalidDataException(string.Format("Expected JSON object in {0}.", context));
            }
            return dict;
        }

        public static Dictionary<string, object> GetDict(Dictionary<string, object> parent, string key, string context)
        {
            object raw;
            if (!parent.TryGetValue(key, out raw) || raw == null)
            {
                throw new InvalidDataException(string.Format("Missing object field '{0}' in {1}.", key, context));
            }
            Dictionary<string, object> dict = raw as Dictionary<string, object>;
            if (dict == null)
            {
                throw new InvalidDataException(string.Format("Expected object for '{0}' in {1}.", key, context));
            }
            return dict;
        }

        public static Dictionary<string, object> GetOptionalDict(Dictionary<string, object> parent, string key, string context)
        {
            object raw;
            if (!parent.TryGetValue(key, out raw) || raw == null)
            {
                return null;
            }
            Dictionary<string, object> dict = raw as Dictionary<string, object>;
            if (dict == null)
            {
                throw new InvalidDataException(string.Format("Expected object for '{0}' in {1}.", key, context));
            }
            return dict;
        }

        public static object[] GetList(Dictionary<string, object> parent, string key, string context)
        {
            object raw;
            if (!parent.TryGetValue(key, out raw) || raw == null)
            {
                throw new InvalidDataException(string.Format("Missing array field '{0}' in {1}.", key, context));
            }
            object[] arr = raw as object[];
            if (arr != null)
            {
                return arr;
            }
            ArrayList list = raw as ArrayList;
            if (list != null)
            {
                return list.ToArray();
            }
            throw new InvalidDataException(string.Format("Expected array for '{0}' in {1}.", key, context));
        }

        public static string GetString(Dictionary<string, object> parent, string key, string context)
        {
            object raw;
            if (!parent.TryGetValue(key, out raw) || raw == null)
            {
                throw new InvalidDataException(string.Format("Missing string field '{0}' in {1}.", key, context));
            }
            string s = raw as string;
            if (s == null)
            {
                throw new InvalidDataException(string.Format("Expected string for '{0}' in {1}.", key, context));
            }
            return s;
        }

        public static int GetInt(Dictionary<string, object> parent, string key, string context)
        {
            object raw;
            if (!parent.TryGetValue(key, out raw) || raw == null)
            {
                throw new InvalidDataException(string.Format("Missing integer field '{0}' in {1}.", key, context));
            }
            return AsInt(raw, key, context);
        }

        public static int? GetOptionalInt(Dictionary<string, object> parent, string key, string context)
        {
            object raw;
            if (!parent.TryGetValue(key, out raw) || raw == null)
            {
                return null;
            }
            return AsInt(raw, key, context);
        }

        public static double GetDouble(Dictionary<string, object> parent, string key, string context)
        {
            object raw;
            if (!parent.TryGetValue(key, out raw) || raw == null)
            {
                throw new InvalidDataException(string.Format("Missing number field '{0}' in {1}.", key, context));
            }
            return AsDouble(raw, key, context);
        }

        public static double? GetOptionalDouble(Dictionary<string, object> parent, string key, string context)
        {
            object raw;
            if (!parent.TryGetValue(key, out raw) || raw == null)
            {
                return null;
            }
            return AsDouble(raw, key, context);
        }

        public static int[] GetIntArray(Dictionary<string, object> parent, string key, string context)
        {
            object[] raw = GetList(parent, key, context);
            int[] result = new int[raw.Length];
            for (int i = 0; i < raw.Length; i++)
            {
                result[i] = AsInt(raw[i], string.Format("{0}[{1}]", key, i), context);
            }
            return result;
        }

        public static double[] GetDoubleArray(Dictionary<string, object> parent, string key, string context)
        {
            object[] raw = GetList(parent, key, context);
            double[] result = new double[raw.Length];
            for (int i = 0; i < raw.Length; i++)
            {
                result[i] = AsDouble(raw[i], string.Format("{0}[{1}]", key, i), context);
            }
            return result;
        }

        public static double[] GetOptionalDoubleArray(Dictionary<string, object> parent, string key, string context)
        {
            object raw;
            if (!parent.TryGetValue(key, out raw) || raw == null)
            {
                return null;
            }
            return GetDoubleArray(parent, key, context);
        }

        public static int AsInt(object raw, string field, string context)
        {
            if (raw == null || raw is bool)
            {
                throw new InvalidDataException(string.Format("Expected integer for '{0}' in {1}.", field, context));
            }
            if (raw is int)
            {
                return (int)raw;
            }
            if (raw is long)
            {
                long l = (long)raw;
                if (l < int.MinValue || l > int.MaxValue)
                {
                    throw new InvalidDataException(string.Format("Integer out of range for '{0}' in {1}.", field, context));
                }
                return (int)l;
            }
            if (raw is decimal)
            {
                decimal dec = (decimal)raw;
                if (dec != Math.Truncate(dec) || dec < int.MinValue || dec > int.MaxValue)
                {
                    throw new InvalidDataException(string.Format("Expected integer for '{0}' in {1}.", field, context));
                }
                return (int)dec;
            }
            if (raw is double)
            {
                double d = (double)raw;
                if (double.IsNaN(d) || double.IsInfinity(d) || d != Math.Truncate(d) || d < int.MinValue || d > int.MaxValue)
                {
                    throw new InvalidDataException(string.Format("Expected integer for '{0}' in {1}.", field, context));
                }
                return (int)d;
            }
            throw new InvalidDataException(string.Format("Expected integer for '{0}' in {1}.", field, context));
        }

        public static double AsDouble(object raw, string field, string context)
        {
            if (raw == null || raw is bool)
            {
                throw new InvalidDataException(string.Format("Expected finite number for '{0}' in {1}.", field, context));
            }
            double value;
            if (raw is int)
            {
                value = (int)raw;
            }
            else if (raw is long)
            {
                value = (long)raw;
            }
            else if (raw is decimal)
            {
                value = Convert.ToDouble((decimal)raw, CultureInfo.InvariantCulture);
            }
            else if (raw is double)
            {
                value = (double)raw;
            }
            else if (raw is float)
            {
                value = (float)raw;
            }
            else
            {
                throw new InvalidDataException(string.Format("Expected finite number for '{0}' in {1}.", field, context));
            }

            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new InvalidDataException(string.Format("Non-finite number for '{0}' in {1}.", field, context));
            }
            return value;
        }
    }
}
