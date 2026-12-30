package handler

import (
	"imaskop/internal/service"
	"net/http"
	"net/http/httptest"
	"testing"
)

func TestVehicleStreamRequiresAuth(t *testing.T) {
	srv := httptest.NewServer((&API{Service: &service.Service{}}).Routes())
	defer srv.Close()

	resp, err := http.Get(srv.URL + "/api/vehicles/stream")
	if err != nil {
		t.Fatalf("request failed: %v", err)
	}
	defer resp.Body.Close()

	if resp.StatusCode != http.StatusUnauthorized {
		t.Fatalf("expected 401 Unauthorized without bearer token, got %d", resp.StatusCode)
	}
}

func TestVehicleStreamRequiresDatabase(t *testing.T) {
	srv := httptest.NewServer((&API{}).Routes())
	defer srv.Close()

	resp, err := http.Get(srv.URL + "/api/vehicles/stream")
	if err != nil {
		t.Fatalf("request failed: %v", err)
	}
	defer resp.Body.Close()

	if resp.StatusCode != http.StatusServiceUnavailable {
		t.Fatalf("expected 503 Service Unavailable without database, got %d", resp.StatusCode)
	}
}
