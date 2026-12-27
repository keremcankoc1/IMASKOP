package service

import (
	"context"
	"math/rand/v2"
	"time"

	"imaskop/internal/model"
)

type VehiclePositionEvent struct {
	VehicleID string    `json:"vehicle_id"`
	Plate     string    `json:"plate"`
	Status    string    `json:"status"`
	Lat       float64   `json:"lat"`
	Lon       float64   `json:"lon"`
	SpeedKmh  float64   `json:"speed_kmh"`
	Timestamp time.Time `json:"timestamp"`
}

func (s *Service) LiveVehiclePositions(ctx context.Context, u model.User) ([]VehiclePositionEvent, error) {
	rows, err := s.Store.DB.QueryContext(ctx,
		"SELECT v.id, v.plate, v.status, v.latitude, v.longitude, COALESCE(v.location_updated_at, v.updated_at) FROM vehicles v JOIN companies c ON c.id=v.company_id WHERE v.latitude IS NOT NULL AND v.longitude IS NOT NULL AND ($1 <> 'COMPANY' OR c.owner_id=$2) ORDER BY v.updated_at DESC LIMIT 200",
		u.Role, u.ID,
	)
	if err != nil {
		return nil, err
	}
	defer rows.Close()

	events := []VehiclePositionEvent{}
	for rows.Next() {
		var e VehiclePositionEvent
		if err := rows.Scan(&e.VehicleID, &e.Plate, &e.Status, &e.Lat, &e.Lon, &e.Timestamp); err != nil {
			return nil, err
		}
		events = append(events, e)
	}
	if err := rows.Err(); err != nil {
		return nil, err
	}
	return events, nil
}

type TelemetrySimulator struct {
	vehicles []VehiclePositionEvent
	rng      *rand.Rand
}

func NewTelemetrySimulator() *TelemetrySimulator {
	now := time.Now().UTC()
	return &TelemetrySimulator{
		rng: rand.New(rand.NewPCG(uint64(now.UnixNano()), 42)),
		vehicles: []VehiclePositionEvent{
			{VehicleID: "sim-1", Plate: "34 AFD 001", Status: "EN_ROUTE", Lat: 41.0082, Lon: 28.9784, SpeedKmh: 45, Timestamp: now},
			{VehicleID: "sim-2", Plate: "34 AFD 002", Status: "EN_ROUTE", Lat: 41.0422, Lon: 29.0083, SpeedKmh: 38, Timestamp: now},
			{VehicleID: "sim-3", Plate: "34 AFD 003", Status: "IN_USE", Lat: 40.9909, Lon: 29.0292, SpeedKmh: 15, Timestamp: now},
		},
	}
}

func (t *TelemetrySimulator) Step() []VehiclePositionEvent {
	now := time.Now().UTC()

	for i := range t.vehicles {
		t.vehicles[i].Lat += (t.rng.Float64() - 0.5) * 0.002
		t.vehicles[i].Lon += (t.rng.Float64() - 0.5) * 0.002
		t.vehicles[i].SpeedKmh = 20 + t.rng.Float64()*40
		t.vehicles[i].Timestamp = now
	}

	out := make([]VehiclePositionEvent, len(t.vehicles))
	copy(out, t.vehicles)
	return out
}
