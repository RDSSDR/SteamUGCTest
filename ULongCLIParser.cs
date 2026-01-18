using System;
using System.Collections.Generic;
using System.Text;
using Zorro.Core.CLI;

namespace SteamTest
{
    [TypeParser(typeof(ulong))]
    public class ULongCLIParser : CLITypeParser
    {
        public override object Parse(string str)
        {
            return ulong.Parse(str);
        }

        public override List<ParameterAutocomplete> FindAutocomplete(string parameterText)
        {
            List<ParameterAutocomplete> list = new List<ParameterAutocomplete>();
            if (string.IsNullOrEmpty(parameterText))
            {
                list.Add(new ParameterAutocomplete(((ulong)0).ToString()));
                list.Add(new ParameterAutocomplete(ulong.MaxValue.ToString()));
            }
            return list;
        }
    }

}
