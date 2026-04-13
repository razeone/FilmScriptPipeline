# FilmScriptPipeline

FilmScriptPipeline is a multi-agent pipeline designed for analyzing, generating, validating, and rewriting film scripts. It supports multiple backends such as Azure OpenAI, Azure AI Foundry, and Ollama.

## How It Works

The pipeline consists of four stages:
1. **Analyst**: Analyzes tone, style, character consistency, and continuity.
2. **Writer**: Generates scenes, dialogues, and worldbuilding elements.
3. **Validator**: Verifies coherence and detects contradictions.
4. **Rewriter**: Fixes issues found during validation.

## Usage

### Running the Application
You can run the application using the following commands:

#### Inline Text Input
```pwsh
dotnet run --project .\src\FilmScriptPipeline.Cli\FilmScriptPipeline.Cli.csproj -- pipeline --input "Your script or prompt here"
```

#### File Input
```pwsh
dotnet run --project .\src\FilmScriptPipeline.Cli\FilmScriptPipeline.Cli.csproj -- pipeline --file "path\to\your\script.txt"
```

#### Additional Options
- `--output`: Specify a file path to save the output.
- `--verbose`: Enable detailed output for debugging.

### Example
```pwsh
dotnet run --project .\src\FilmScriptPipeline.Cli\FilmScriptPipeline.Cli.csproj -- pipeline --file ".\scripts-folder\hackear.txt" --output ".\output-folder\result.txt" --verbose
```

## Environment Variables
The application uses the following environment variables:
- `FILM_PIPELINE_BACKEND`: Backend to use (e.g., `azure-openai`).
- `AZURE_OPENAI_ENDPOINT`: Azure OpenAI endpoint.
- `AZURE_OPENAI_SLM_DEPLOYMENT`: Deployment name for the SLM model.
- `AZURE_OPENAI_LLM_DEPLOYMENT`: Deployment name for the LLM model.

## Notes
- Ensure the input file exists and is accessible.
- Use either `--input` or `--file` to provide input, but not both.
- The application can also read from stdin if input is piped.

## Troubleshooting
- If the application fails to run, ensure all dependencies are restored and the project builds successfully:
  ```pwsh
  dotnet clean; dotnet restore; dotnet build
  ```
- Check the environment variables for correct configuration.

## Contributing
Feel free to contribute to the project by submitting issues or pull requests.