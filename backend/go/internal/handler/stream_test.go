package handler

import (
	"bufio"
	"encoding/json"
	"imaskop/internal/service"
	"net/http"
	"net/http/httptest"
	"strings"
	"testing"
)

func TestVehicleStreamSSE(t *testing.T) {
	srv := httptest.NewServer((&API{}).Routes())
	defer srv.Close()

	resp, err := http.Get(srv.URL + "/api/vehicles/stream")
	if err != nil {
		t.Fatalf("stream request failed: %v", err)
	}
	defer resp.Body.Close()

	if ct := resp.Header.Get("Content-Type"); !strings.HasPrefix(ct, "text/event-stream") {
		t.Fatalf("expected text/event-stream, got %q", ct)
	}

	var events [][]service.VehiclePositionEvent
	scanner := bufio.NewScanner(resp.Body)
	for scanner.Scan() {
		line := scanner.Text()
		if !strings.HasPrefix(line, "data: ") {
			continue
		}

		raw := strings.TrimPrefix(line, "data: ")
		var batch []service.VehiclePositionEvent
		if err := json.Unmarshal([]byte(raw), &batch); err != nil {
			t.Fatalf("invalid json: %v", err)
		}
		events = append(events, batch)
		t.Logf("Event %d -> %s: (%.5f, %.5f) %.1f km/h", len(events), batch[0].Plate, batch[0].Lat, batch[0].Lon, batch[0].SpeedKmh)
		if len(events) == 2 {
			break
		}
	}

	if len(events) < 2 {
		t.Fatalf("expected 2 events, got %d", len(events))
	}
	if events[0][0].Lat == events[1][0].Lat && events[0][0].Lon == events[1][0].Lon {
		t.Errorf("vehicle did not move between SSE events")
	}
}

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

func TestVehicleStreamSimMode(t *testing.T) {
	srv := httptest.NewServer((&API{}).Routes())
	defer srv.Close()

	resp, err := http.Get(srv.URL + "/api/vehicles/stream?mode=sim")
	if err != nil {
		t.Fatalf("sim stream request failed: %v", err)
	}
	defer resp.Body.Close()

	if ct := resp.Header.Get("Content-Type"); !strings.HasPrefix(ct, "text/event-stream") {
		t.Fatalf("expected text/event-stream, got %q", ct)
	}

	scanner := bufio.NewScanner(resp.Body)
	for scanner.Scan() {
		line := scanner.Text()
		if !strings.HasPrefix(line, "data: ") {
			continue
		}
		var batch []service.VehiclePositionEvent
		if err := json.Unmarshal([]byte(strings.TrimPrefix(line, "data: ")), &batch); err != nil {
			t.Fatalf("invalid json: %v", err)
		}
		if len(batch) != 3 {
			t.Fatalf("expected 3 simulated vehicles, got %d", len(batch))
		}
		return
	}
	t.Fatalf("no SSE data event received for mode=sim")
}
