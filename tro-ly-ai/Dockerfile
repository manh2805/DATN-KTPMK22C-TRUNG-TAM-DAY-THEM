FROM python:3.13-slim
WORKDIR /app
COPY requirements.txt .
RUN pip install --no-cache-dir -r requirements.txt
COPY app/ app/
# Không chạy bằng quyền root
RUN useradd --system troly
USER troly
CMD ["uvicorn", "app.main:app", "--host", "0.0.0.0", "--port", "8000"]
