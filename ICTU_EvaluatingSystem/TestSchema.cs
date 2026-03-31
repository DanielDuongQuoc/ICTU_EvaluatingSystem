using System;
using System.Collections.Generic;
using Google.GenAI.Types;

class TestSchema
{
    public void Test()
    {
        var schema = new Schema
        {
            Type = Google.GenAI.Types.Type.Array,
            Items = new Schema
            {
                Type = Google.GenAI.Types.Type.Object,
                Properties = new Dictionary<string, Schema>
                {
                    { "QuestionContent", new Schema { Type = Google.GenAI.Types.Type.String } },
                    { "FixedRubric", new Schema { Type = Google.GenAI.Types.Type.String } }
                },
                Required = new List<string> { "QuestionContent", "FixedRubric" }
            }
        };

        var config = new GenerateContentConfig
        {
            ResponseMimeType = "application/json",
            ResponseSchema = schema
        };
    }
}
