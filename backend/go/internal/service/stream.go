package service

import (
	"context"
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
