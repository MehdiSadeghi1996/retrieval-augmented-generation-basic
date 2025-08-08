# RAG-Basic (.NET 8 + Semantic Kernel + Ollama + Qdrant)

A minimal **Retrieval-Augmented Generation** (RAG) implementation in **.NET 8** using [Microsoft Semantic Kernel](https://github.com/microsoft/semantic-kernel).  
Runs **fully locally** with:

- **Ollama** hosting:
    - **Gemma 3 / Gemini 3** (LLM) for text generation
    - **BGE-M3** for embedding generation
- **Qdrant** as the local vector database for storing & retrieving embeddings

---

##  Features
- Fully offline — no external API calls
- Uses Semantic Kernel to orchestrate LLM and embeddings
- Stores document vectors in Qdrant and retrieves via semantic similarity
- Modular — swap models or DB easily

---

##  Setup

```bash
version: "3.9"

services:
  ollama:
    image: ollama/ollama:latest
    container_name: ollama
    ports:
      - "11434:11434"
    restart: unless-stopped
    tty: true
    volumes:
      - ./ollama-data:/root/.ollama

  qdrant:
    image: qdrant/qdrant:latest
    container_name: qdrant
    ports:
      - "6333:6333"
      - "6334:6334"
    restart: unless-stopped
    volumes:
      - qdrant_storage:/qdrant/storage

volumes:
  qdrant_storage:
```

```bash
docker exec -it ollama ollama pull gemma3:4b   # LLM
docker exec -it ollama ollama pull bge-m3      # Embedding model
```