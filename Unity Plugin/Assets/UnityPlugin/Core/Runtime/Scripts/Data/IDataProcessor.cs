using UnityEngine;

namespace Noraxon.UnityPlugin.MocapData
{
    /// <summary>
    /// Defines a generic data parser from raw bytes to a structured type.
    /// </summary>
    /// <typeparam name="TParsed">The output data type after parsing.</typeparam>
    public interface IDataParser<out TParsed>
    {
        TParsed Parse(byte[] data);
    }
}